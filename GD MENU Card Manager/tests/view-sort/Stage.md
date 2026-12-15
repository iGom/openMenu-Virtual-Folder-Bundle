# Stage 01B — single-column view sorting

The owner passed all of Stage 01A on `65988a8`. This stage extends that baseline to the ten data columns of both Windows clients. The Info button has no sort key. Update this file on the final push of a stage to start the Windows checks. Intermediate commits on this branch do not run the workflow.

## Expected order

Click a data header for ascending, descending and then card order. Switching headers starts over at ascending. The current filter survives the third click. Menu rows (SD 01 or a recognized menu disc) stay first when visible. Unavailable keys stay last in either direction. Ties follow the current card order.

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

Switching to gdMenu clears a sort on Folder, Artwork or Type. Sort List remains an explicit card-order command. Active sorting or filtering disables moves, indexed drops and sorting a selection.

## Automated checks

Each Windows job restores the test project for one client with the CardClient property. Both app projects share the same assembly name. The Windows jobs construct each MainWindow without showing it and raise the actual grid's sorting event. They check the three states for each key, reference identity and SD numbers, multi-selection before and after each sort direction and reset, move guards, filters, live title changes, mode switches, Sort List and Undo. S01-13 runs Manager.Save in two isolated directories. The mock game files are identity markers with metadata supplied in memory. The real menu builder produces the menu disc. The checks compare the generated menu text, disc list, game markers and sidecars after renumbering 02, 10, 100 to 02, 03, 04.

## Interactive acceptance

- S01-01–07 and S01-14. Open each build on a test copy. Check legibility, arrows, the display-order hint, three clicks and switching keys. Check both menu modes.
- S01-08–09. Multi-select, rename and cancel a cell edit. Verify the same games remain targeted. Try row dragging, file drops, both move buttons and selection sorting. Reset the sort and confirm normal movement returns.
- S01-10–12. Test next-match navigation, filtering, filter reset, additions, removal and Undo/Redo. Check the source order after a real Sort List and Undo.
- S01-13. For a real-image comparison, use independent copies of the same card directory. Compare an unsorted save with a save under a visibly different Title or Folder order. Check folder numbers, disc identity, DISCLIST.TXT and the records in MENU_DEBUG.TXT with Debug enabled.
