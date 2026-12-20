# GD MENU Card Manager · View Sorting & Colors

This Windows x64 WPF build of [the openMenu Virtual Folder Bundle](https://github.com/DerekPascarella/openMenu-Virtual-Folder-Bundle) requires the x64 .NET 10 Desktop Runtime. Keep the `tools` directory beside `GDMENUCardManager.exe`.

## Preview a different order

Click a column heading to cycle through ascending, descending and unsorted. Shift+click another column to break ties. The numbers on the headings show which key applies first. In openMenu, **Group by Folder** uses the primary folder. Alternative folders can match **Folder Filter** without duplicating games.

Typing in Search/Filter highlights matches. The magnifying glass finds the next one. The funnel applies the text as a filter. The list header shows the applied text and matching row count even while you type a different search. Use the × beside either filter to remove just that filter.

## Change the order on the card

**Save Changes** uses the underlying list order. **Reset View** shows that order and clears search, filters, grouping and header sorting. It keeps your colors.

To use the displayed order on the card, clear both filters and confirm **Apply View Order**. This includes every game in collapsed groups. The menu stays at SD 01. Check the result and use Ctrl+Z or Ctrl+Y to undo or redo before saving. **Save Changes** renumbers the SD folders and rebuilds the menu. When the first save adds a menu, prior undo history expires.

**Sort List** separately changes the save order by folder and title in openMenu, or by title in gdMenu.

## Personalize the view

Choose the app theme under **Appearance**. In openMenu, right-click a game to assign a color to the game, selection or folder. **Manage colors** lists overrides. **Disable Colors** keeps them for later. Windows high contrast takes priority.

The app stores sort keys and appearance settings in `%LOCALAPPDATA%\GDMENUCardManager\view.json`. Folder colors follow the exact virtual path across cards. Game colors use the image location and sampled contents. Saving through the manager updates locations. External moves and drive-letter changes may require reassignment.

## Updates

The built-in updater checks upstream releases by default. Installing an upstream package can replace these WPF features. Get builds with these controls from [the View Sorting & Colors branch](https://github.com/iGom/openMenu-Virtual-Folder-Bundle/actions?query=branch%3Astage%2F01a-wpf-view-sort).
