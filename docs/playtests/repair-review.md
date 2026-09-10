# Serviceable repair review — September 9, 2026

The Medic reconsideration snapshot included wounded airborne allies, although repair application and local repair acquisition both reject airborne targets. Aircraft entering, leaving or being damaged nearby could therefore trigger a model request that cannot address the supposed patient.

Patient change detection now excludes airborne units. Three regression checks verify that damaged friendly aircraft do not wake a stable Medic review, a wounded ground ally still does, and the local repair response selects that ally while rejecting the stale standby response. All 631 source checks passed. This removes one unnecessary trigger; it does not establish a measured full-match inference latency improvement. Existing 90-percent health review threshold and six-tile awareness range are unchanged.

The rebuilt macOS archive independently passed 631 checks, UI lifecycle, six tutorial cases, naval training, checksum/CRC and signature verification. See repair-review-archive.log.
