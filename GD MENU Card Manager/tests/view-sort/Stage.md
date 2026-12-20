# Stage 09 — WPF win-x64 on .NET 10 (v1.7.3-ateam)

The Windows workflow publishes one WPF x64 build when a completed stage updates this file. Intermediate commits leave the workflow idle.

## Expected order

Click a single header for ascending, descending and then card order. Shift+click adds another key, reverses it or removes it. Numbers show the priority of active keys. A plain click replaces multiple keys with the clicked column in ascending order. Clear sort restores card order and keeps the active filter. Menu rows (SD 01 or a recognized menu disc) stay first when visible. Unavailable keys stay last in either direction. Ties follow the current card order.

| Header | Comparison |
| --- | --- |
| Location | Display labels Other and SD card |
| SD # | Numeric folder number, with unassigned items last |
| Size | Bytes, with zero treated as unavailable |
| Title, Folder | Case-insensitive title or full primary path |
| Serial, Type | Displayed archive-aware values |
| Artwork | Absent before present, then pending or unavailable |
| Disc | Numeric disc number, then numeric total |
| Region | Normalized JUE code |

The WPF client saves the preferred keys and directions in `%LOCALAPPDATA%\GDMENUCardManager\view.json`. Switching to gdMenu temporarily omits Folder, Artwork and Type. Returning to openMenu restores them unless the user changed the sort. Sort List remains an explicit card-order command. Active sorting or filtering disables moves, indexed drops and sorting a selection.

## Automatic folder colors

Folder colors is on by default in openMenu. It colors each row from the full, normalized primary folder path using a stable case-sensitive hash. Additional folders, serials and SD positions do not determine the color. Renaming a folder recalculates its tint. Folders can share a tint. The menu, games without a primary folder, gdMenu and high-contrast mode keep the current neutral background. Selection takes priority over search, which takes priority over the folder tint.

The switch persists alongside the view sort settings for this Windows user. Disabling it leaves the card and the sort order untouched.

## Manual colors

Use the row menu to assign or reset a game, the selection or its primary folder. The picker accepts #RRGGBB or three decimal channels and offers swatches and the Windows color dialog. Manage colors lists local assignments and can regenerate the automatic palette. Automatic applies manual overrides first. Manual only skips generated tints. Disable preserves all settings. Selection and search stay on top.

Folder overrides belong to the exact virtual path across cards. Renaming a folder uses the new path's color. Game overrides use the physical location plus sampled content, independent of title and serial. Only known locations are checked on load. Saved renumbering updates the locations. External moves and drive-letter changes can require reassignment. Sampling is not a full-file comparison. Unreadable images retain only a temporary override until a successful refresh. S05 checks the picker, display modes, saved colors, renumbering and replacement track data.

## Folder filtering

Folder Filter matches any checked full path. Include Alternative Folders adds secondary matches, still one row per game. No folder represents only unassigned games. The text filter narrows the same view. The list header shows the matching and total row counts. The × beside the applied text clears that filter while retaining a different search query and any folder restriction. The × beside Folder Filter removes only the folder restriction. The search toolbar reset removes both filters.

Show Only This Folder uses the clicked game's primary path. Select All in This Folder targets matching games from the current view. Both honor the active alternative-path option. The filter is temporary and cleared on card reload or when leaving openMenu. S06 covers the picker, commands, updated metadata, added rows and removal.

## Grouping and Reset View

Group by Folder uses the full primary path, even for games included by an alternative path. The menu stays separate. Each header shows the visible game count. Group expansion survives sorting and filtering until grouping is turned off. Collapsing a group deselects its hidden games. Search opens the matching group. Grouping disables manual moves and indexed drops.

Reset View clears search, text and folder filters, grouping and saved sort keys. The local color mode, palette and manual overrides survive. Folder filters and grouping are temporary, scoped to the current card session in openMenu.

## Apply View Order

Sort headers and grouping only change the display. Apply View Order asks for confirmation before using the complete displayed order as the new save order. The flattened view includes collapsed groups and off-screen games. Both filters must be clear. A search highlight by itself is safe. The command checks every object against the source and rejects stale confirmations.

Apply keeps the menu first, clears grouping and the saved sort, and records a single Undo step when the source order changes. Reset View keeps that order. Save Changes performs the actual SD renumbering and menu rebuild. Sort List remains available as a separate command. A cancelled save preserves the applied order and Undo history. If a first save or recovery inserts a menu, WPF clears snapshots that could remove SD 01. Renumbering the same rows preserves history.

## Appearance

Appearance in the Games List header changes the WPF application theme in both menu modes. System follows the Windows app preference. Light and Dark override it until high contrast takes priority. Native dialogs use their Windows appearance.

The openMenu game list supports Whole row or Folder cell and intensity from 0 to 100 percent. Classic preserves the original palette. Vivid, Warm and Cool use the same stable folder identity and saved palette seed. The intensity slider blends a display copy against the current background, preserving manual RGB values. All options share the local view settings file.

## Automated checks

The WPF job constructs the application grid without starting drive detection. S01 checks all header cycles, source identities, SD numbers, selection, filtering, edits, menu modes, Sort List and history. S01-13 compares two real Manager.Save calls on synthetic directories, including the generated menu, disc list, sidecars and image markers.

S02 covers the search and filter commands, live title and serial matches, folder edit commit and cancellation, selection after Undo/Redo, safe removal, movement after reset and multi-row drops. The tests call the WPF handlers directly and resolve the internal drop handler from the running window assembly. They do not simulate physical input.

Only committed cell edits change the game. Use Enter on an empty folder editor to clear the folder. Search text can change independently of the applied filter. Filter changes preserve the card's Undo and Redo stacks.

S03 checks a three-key order, live changes to secondary keys, priority indicators, reduced keys in gdMenu, clearing the sort under a filter, a settings round trip and invalid input. The save comparison uses Folder descending and Title ascending in the sorted view.

S04 checks known colors for light and dark backgrounds and lays out the WPF grid to inspect row brushes, header priority numbers, mode changes, selection and search. A temporary settings file checks that the color switch and sort keys survive together.

S07 checks the WPF group containers, expansion state, live edits, folder and text filters, selection and persisted colors after Reset View. A third Manager.Save compares the same card data with collapsed groups, two sort keys and manual colors, then verifies color assignments after renumbering.

S08 checks Apply cancellation, blocked filters, collapsed groups with multiple keys, a changed source during confirmation, pending games, Reset View and Undo/Redo. A fourth isolated Manager.Save verifies the explicitly applied order, image count, identifiers, menu, disc list and color restoration.

The appearance checks exercise theme switching, the WPF grid selection corner, reopened context menus in Light and Dark, control templates and brushes, matching text, folder-only scope, palette choices, intensity and preference reload. Simulated Windows preference changes exercise the system and high-contrast transitions without modifying the runner settings.

## WPF release checks

Stage 09 incorporates main at 46f576b. WPF now uses the x64 .NET 10 Desktop Runtime and the SDK selected by global.json. Core builds for .NET 10 and retains its .NET 8 target for Avalonia. Windows tests default to WPF. The CardClient property still allows explicit selection. The WPF title and About box identify the View Sorting & Colors build. The update dialogs explain that installing upstream may replace these features.

S09-01 and S09-02 extend the four save scenarios with the 1.7.3 progress window, first-menu item count, alternative folder metadata, cancellation and invalidation of pre-menu history. S09-04 and S09-05 cover the filtered count and the controls for clearing filters, applying a view and saving.

S09-06 holds a real exclusive lock on a temporary DISCDB.JSON and releases it in the WPF retry callback. It checks a fresh read of the database, restored game color and sorting, cleared filters and grouping, and unchanged database contents. S09-07 constructs the About and update dialogs without contacting the updater.

S09-03 checks the version, Windows x64 binaries, required files and published menu data against the Git LFS digests. The workflow pins the SHA-256 of the matching upstream archive and extracts only redump2cdi.exe. It uploads a single WPF package with the version, stage and commit in its name.

NET10-01 reads a fixed Stage 09 view.json sample and verifies that changing intensity preserves the sort keys, theme and all color assignments. NET10-02 verifies the running process and the target frameworks of WPF, Core and the test assembly. NET10-03 checks the published runtimeconfig.json for the .NET 10 Windows Desktop framework.

NET10-04 through NET10-07 limit stream reads to three bytes at a time. They cover short text descriptors, MDS and CDI headers, incomplete input, unaligned block updates, PVR probes and TAR detection. The Windows job also compiles the shared Core .NET 8 target for compatibility, without packaging another application.
