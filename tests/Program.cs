using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OPLSkating;

internal static class Program
{
    private static int checks;
    private static readonly Dictionary<short, OpCode> Opcodes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.FieldType == typeof(OpCode))
        .Select(f => (OpCode)f.GetValue(null)).ToDictionary(op => op.Value);

    public static int Main(string[] args)
    {
        try
        {
            string root = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
            string game = args.Length > 1 ? args[1] : @"C:\Program Files (x86)\Steam\steamapps\common\Puck";
            string workshop = args.Length > 2 ? args[2] : @"C:\Program Files (x86)\Steam\steamapps\workshop\content\2994020\3670938826\CompetitiveSkating.dll";
            CheckConfiguration(root);
            CheckOriginalDefaults(root, workshop);
            CheckSprintFatigue();
            CheckGameContracts(root, Path.Combine(game, "Puck_Data", "Managed"));
            Console.WriteLine("PASS: " + checks + " checks (requested preset, configuration, sprint fatigue, and current Puck API).");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
    }

    private static void MustReject(Action action, string message)
    {
        try { action(); }
        catch (Exception e) when (e is InvalidDataException || e is JsonException)
        {
            checks++;
            return;
        }
        throw new InvalidOperationException(message);
    }

    private static void CheckConfiguration(string root)
    {
        string dir = Path.Combine(Path.GetTempPath(), "OPLSkating-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "nested", SkatingConfig.FileName);
        SkatingConfig first = SkatingConfig.LoadOrCreate(path);
        Check(File.Exists(path), "Config was not created.");
        Check(first.Physics.GlobalMaxGroundSpeed == 14.5f, "Unexpected initial speed cap.");

        first.Physics.GlobalMaxGroundSpeed = 13.2f;
        first.Physics.SoftenBodyHits = false;
        first.MovementOverrides["drag"] = 0.1f;
        first.PlayerBodyOverrides["jumpVelocity"] = 7f;
        File.WriteAllText(path, first.ToJson());
        string saved = File.ReadAllText(path);
        SkatingConfig loaded = SkatingConfig.LoadOrCreate(path);
        Check(loaded.Physics.GlobalMaxGroundSpeed == 13.2f && !loaded.Physics.SoftenBodyHits, "Custom physics were lost.");
        Check(loaded.MovementOverrides["drag"] == 0.1f && loaded.PlayerBodyOverrides["jumpVelocity"] == 7f, "Underlying overrides were lost.");
        Check(File.ReadAllText(path) == saved, "A complete, valid config was unnecessarily rewritten.");

        File.WriteAllText(path, "{\"Physics\":{\"GlobalMaxGroundSpeed\":12.3},\"MovementOverrides\":{\"drag\":0.05}}");
        SkatingConfig partial = SkatingConfig.LoadOrCreate(path);
        Check(partial.Physics.GlobalMaxGroundSpeed == 12.3f && partial.Physics.TackleForceMultiplier == 0.07f, "Missing physics settings did not retain defaults.");
        Check(partial.MovementOverrides.Count == 18 && partial.PlayerBodyOverrides.Count == 27, "Missing game override keys were not populated.");
        JObject preset = JObject.Parse(File.ReadAllText(Path.Combine(root, "tests", "Fixtures", "default-settings.json")));
        JObject requested = (JObject)preset["Settings"];
        foreach (var pair in requested)
        {
            FieldInfo field = typeof(PhysicsSettings).GetField(pair.Key);
            Check(field != null && (float)field.GetValue(new PhysicsSettings()) == pair.Value.ToObject<float>(),
                "Requested default mismatch: " + pair.Key);
        }
        File.WriteAllText(path, preset.ToString());
        SkatingConfig imported = SkatingConfig.LoadOrCreate(path);
        JObject importedPhysics = JObject.Parse(imported.ToJson())["Physics"] as JObject;
        foreach (var pair in requested)
            Check(importedPhysics[pair.Key].ToObject<float>() == pair.Value.ToObject<float>(),
                "Settings-wrapper import changed " + pair.Key);
        Check(JObject.Parse(File.ReadAllText(path))["Settings"] == null, "Legacy wrapper was not migrated.");
        Check(imported.MovementOverrides.Count == 18, "Legacy import omitted underlying overrides.");
        foreach (string invalid in new[]
        {
            "{", "null", "{\"Physics\":null}", "{\"Physics\":{\"GlobalMaxGroundSpeed\":0}}",
            "{\"Physics\":{\"GlobalMaxGroundSpeed\":\"NaN\"}}",
            "{\"Physics\":{\"CrossoverPerfectWindow\":0.6,\"CrossoverFalloffWindow\":0.1}}",
            "{\"MovementOverrides\":{\"drag\":-1}}", "{\"MovementOverrides\":{\"typo\":1}}",
            "{\"PlayerBodyOverrides\":{\"staminaRegenerationRate\":0}}",
            "{\"Physics\":{\"TypoSetting\":1}}", "{\"SchemaVersion\":2}",
            "{\"Settings\":{},\"Physics\":{}}", "{\"Settings\":null}",
            "{\"Physics\":{\"SprintFatigueBuildSeconds\":0}}",
            "{\"Physics\":{\"SprintFatigueRecoverySeconds\":0}}",
            "{\"Physics\":{\"SprintFatigueMinSpeedFraction\":1.1}}",
            "{\"Physics\":{\"SprintFatigueThreshold\":0}}"
        })
        {
            File.WriteAllText(path, invalid);
            MustReject(() => SkatingConfig.LoadOrCreate(path), "Invalid JSON/settings were accepted: " + invalid);
            Check(File.ReadAllText(path) == invalid, "Invalid user config was overwritten.");
        }

        var template = JObject.Parse(File.ReadAllText(Path.Combine(root, "config", SkatingConfig.FileName)));
        Check(JToken.DeepEquals(JObject.Parse(template.ToObject<SkatingConfig>().ToJson()),
            JObject.Parse(new SkatingConfig().ToJson())), "The shipped config differs from runtime defaults.");
        Check(((JObject)template["Physics"]).Count == 104, "Physics settings are missing from the generated config.");
        string sources = string.Join("\n", Directory.GetFiles(root, "*.cs")
            .Where(p => Path.GetFileName(p) != "SkatingConfig.cs").Select(File.ReadAllText));
        foreach (FieldInfo setting in typeof(PhysicsSettings).GetFields())
            Check(sources.Contains("Physics." + setting.Name), "Config setting has no runtime consumer: " + setting.Name);
        Console.WriteLine("Configuration files tested in " + dir);
    }

    // Read initial values from the supplied Workshop DLL's IL, without executing old Unity code.
    private static void CheckOriginalDefaults(string root, string workshop)
    {
        JObject requested = (JObject)JObject.Parse(File.ReadAllText(
            Path.Combine(root, "tests", "Fixtures", "default-settings.json")))["Settings"];
        using var stream = File.OpenRead(workshop);
        using var pe = new PEReader(stream);
        MetadataReader metadata = pe.GetMetadataReader();
        TypeDefinition definition = metadata.TypeDefinitions.Select(metadata.GetTypeDefinition)
            .Single(t => metadata.GetString(t.Name) == "SkatingPlugin");
        MethodDefinition ctor = definition.GetMethods().Select(metadata.GetMethodDefinition)
            .Single(m => metadata.GetString(m.Name) == ".cctor");
        byte[] il = pe.GetMethodBody(ctor.RelativeVirtualAddress).GetILBytes();
        var defaults = new PhysicsSettings();
        var matched = new HashSet<string>();
        object literal = null;
        for (int offset = 0; offset < il.Length;)
        {
            byte first = il[offset++];
            short key = first == 0xfe ? unchecked((short)(0xfe00 | il[offset++])) : first;
            OpCode op = Opcodes[key];
            int operand = offset;
            int size = op.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineI or OperandType.ShortInlineBrTarget or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, offset),
                _ => 4
            };
            offset += size;
            if (op == OpCodes.Stsfld)
            {
                EntityHandle handle = MetadataTokens.EntityHandle(BitConverter.ToInt32(il, operand));
                if (handle.Kind == HandleKind.FieldDefinition)
                {
                    string name = metadata.GetString(metadata.GetFieldDefinition((FieldDefinitionHandle)handle).Name);
                    FieldInfo target = typeof(PhysicsSettings).GetField(name);
                    if (target != null)
                    {
                        Check(literal != null, "Could not read the original initializer for " + name);
                        object expected = target.FieldType == typeof(bool) ? Convert.ToBoolean(literal) : Convert.ToSingle(literal);
                        if (requested.TryGetValue(name, out JToken replacement)) expected = replacement.ToObject<float>();
                        Check(Equals(target.GetValue(defaults), expected), "Unrequested default change: " + name);
                        matched.Add(name);
                    }
                }
            }
            literal = op == OpCodes.Ldc_R4 ? BitConverter.ToSingle(il, operand)
                : op == OpCodes.Ldc_I4_0 ? 0
                : op == OpCodes.Ldc_I4_1 ? 1
                : op == OpCodes.Ldc_I4 ? BitConverter.ToInt32(il, operand)
                : null;
        }
        Check(matched.Count == 72, "Expected to compare all 72 original physics settings, found " + matched.Count);
        Console.WriteLine("All 35 requested settings match; unspecified Workshop defaults remain unchanged.");
    }

    private static void CheckSprintFatigue()
    {
        var defaults = new PhysicsSettings();
        Check(SprintFatigue.SpeedLimit(1f, defaults.GlobalMaxGroundSpeed, defaults.SprintFatigueMinSpeedFraction)
            == defaults.GlobalMaxGroundSpeed, "The requested preset must disable fatigue slowdown.");
        Check(Math.Abs(SprintFatigue.Advance(0f, true, 5f, 20f, 0.1f) - 0.25f) < 0.00001f,
            "Fatigue does not build over the configured duration.");
        Check(SprintFatigue.Advance(0.5f, true, 20f, 20f, 0.1f) == 1f, "Fatigue exceeded full strength.");
        Check(SprintFatigue.Advance(1f, false, 0.1f, 20f, 0.1f) == 0f, "Fatigue did not recover.");
        Check(SprintFatigue.Advance(0f, false, 0.1f, 20f, 0.1f) == 0f, "Fatigue became negative.");
        Check(Math.Abs(SprintFatigue.SpeedLimit(1f, 14.5f, 0.8f) - 11.6f) < 0.00001f,
            "Fatigue speed fraction was not applied.");
    }

    private static void CheckGameContracts(string root, string managed)
    {
        string plugin = Path.Combine(root, "bin", "Release", "netstandard2.1", "OPLSkating.dll");
        using var context = new MetadataLoadContext(new PathAssemblyResolver(
            Directory.GetFiles(managed, "*.dll").Concat(new[] { plugin })), "mscorlib");
        Assembly game = context.LoadFromAssemblyPath(Path.Combine(managed, "Puck.dll"));
        Assembly ui = context.LoadFromAssemblyPath(Path.Combine(managed, "Puck.UI.dll"));
        Assembly port = context.LoadFromAssemblyPath(plugin);
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        int targets = 0;
        foreach (Type patch in port.GetTypes())
        {
            foreach (CustomAttributeData attr in patch.GetCustomAttributesData()
                .Where(a => a.AttributeType.FullName == "HarmonyLib.HarmonyPatch"))
            {
                if (attr.ConstructorArguments.Count < 2) continue;
                Type declaring = (Type)attr.ConstructorArguments[0].Value;
                string name = (string)attr.ConstructorArguments[1].Value;
                Type[] parameters = attr.ConstructorArguments.Count == 3
                    ? ((IList<CustomAttributeTypedArgument>)attr.ConstructorArguments[2].Value).Select(a => (Type)a.Value).ToArray()
                    : Type.EmptyTypes;
                MethodInfo target = attr.ConstructorArguments.Count == 3
                    ? declaring.GetMethod(name, flags, null, parameters, null)
                    : declaring.GetMethods(flags).SingleOrDefault(m => m.Name == name);
                Check(target != null, "Missing Harmony target: " + declaring.Name + "." + name);
                targets++;
            }
        }
        Check(targets == 5, "Unexpected Harmony target count: " + targets);

        Type body = game.GetType("PlayerBody", true);
        Type movement = game.GetType("Movement", true);
        foreach (string field in new SkatingConfig().MovementOverrides.Keys)
            Check(movement.GetField(field, flags)?.FieldType.FullName == "System.Single", "Missing Movement field " + field);
        foreach (string field in new SkatingConfig().PlayerBodyOverrides.Keys.Concat(new[]
        { "tackleSpeedThreshold", "tackleForceThreshold", "tackleForceMultiplier", "tackleBounceMaximumMagnitude" }))
            Check(body.GetField(field, flags)?.FieldType.FullName == "System.Single", "Missing PlayerBody field " + field);
        foreach (string field in new[] { "stamina", "speed" })
            Check(body.GetField(field, flags)?.FieldType.Name == "CompressedNetworkVariable`2", "Missing network variable " + field);
        foreach (string type in new[] { "UIMainMenu", "UIPauseMenu" })
            Check(ui.GetType(type, true).GetField("settingsButton", flags)?.FieldType.FullName == "UnityEngine.UIElements.Button", "Missing menu settings button: " + type);
        Console.WriteLine("Current game patch targets, private fields and menu hooks verified without starting Unity.");
    }
}
