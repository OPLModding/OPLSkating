# OPLSkating

A port of Competitive Skating v1041 from Workshop item `3670938826`, with its skating equations, the OPL default preset, current Puck API support, and JSON physics configuration. Settings outside the OPL preset retain the Workshop defaults.

Built against the locally installed Puck Steam build `27199969`. The plugin targets `netstandard2.1`, matching the current Unity managed assemblies.

The plugin creates this file on enable if it is missing:

```text
C:\Program Files (x86)\Steam\steamapps\common\Puck\config\OPLSkating.json
```
