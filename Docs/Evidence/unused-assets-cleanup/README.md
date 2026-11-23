# Unused assets cleanup evidence

The exact56-asset removal manifest includes every original GUID, file/meta SHA-256 and size. No remaining source artwork was rewritten. Removed files and their metadata can be restored from:

- Git rollback tag: `before-unused-assets-cleanup-2026-11-23` (commit3d9b79d).
- External ZIP: `/Users/zhangshuai/Documents/ChatGPT/Hunt/Backups/clutter-hunt-unused-assets-2026-11-23.zip`.

The ZIP keeps project-relative paths and all.meta files. Restore selected asset/meta pairs to the Unity project root and refresh Unity to retain GUIDs. This is a recovery option; no restore is needed for normal gameplay.

Raw retained-source reduction is1685328 bytes including metadata (~1.61MiB); this is not a measured Player build-size reduction. Most retired files were already outside the build dependency closure.

Independent audit found no unsafe candidates. Full regression after deletion:107/107 EditMode and99/99 PlayMode; native serialized-reference audit reports0 missing references. The Unity Test Runner cleaned its current generated scene normally; timestamped bootstrap scenes are now ignored by Git.
