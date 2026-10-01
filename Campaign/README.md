# Campaign missions

Shipped campaign missions, played in file-name order. Each file is a `MissionDefinition` (format 1) read at run time by
`Scripts/Infrastructure/Campaign/MissionCatalog.cs`; the exported game includes them through the `Campaign/*.json`
entry in `export_presets.cfg`. The format, objective and trigger kinds, and how to translate mission text are in
[docs/CAMPAIGN.md](../docs/CAMPAIGN.md).
