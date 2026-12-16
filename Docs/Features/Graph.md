# Page graph

Choose a page to highlight its connections. Switch **Whole site** to **Neighbors** to see just that page and the pages around it. Choose a tag to show only its pages. Right-click a page to open it or follow one of its links.

```graph
```

## Add a graph

Put this empty block anywhere on a documentation page to show the whole site.

````markdown
```graph
```
````

To start with the current page and its direct neighbors, use the following block.

````markdown
```graph
scope: local
```
````

The optional line accepts exactly `scope: site` (the default) or `scope: local`. Other content stays visible as code. Each graph starts on the page containing it.

## Explore

The legend floats over the top of the graph and groups pages by the first folder in their published path. **Site root** covers pages outside those folders. Each entry shows a color, symbol, and count of visible pages. When the visible pages all belong to one group, the legend stays hidden. The picker includes paths so you can also identify groups by name. Colors and symbols repeat on sites with many sections. With more than six groups, the largest stay in the legend and the others wait behind a **more** entry; it opens a list with a filter field, and a group chosen there joins the legend. A ring marks the selected page.

Choose a group in the legend to highlight its pages and connections in either view. Links to other groups stay visible. The view glides to the group until it fills the middle of the graph. Choose another group to switch, or the same one to clear the highlight and glide back to where you were. A click on an empty spot outside the group's cloud, or Escape, clears it too; a click inside the cloud keeps the group and only lets the selected page rest. Choosing a page of the highlighted group keeps the group and the view as they are; in the whole site it also lets the selected page rest like all others until you choose a page again. In **Neighbors** the page stays selected, since the view is built around it. With the keyboard, Tab to a group and press Enter or Space.

- Click a symbol or use the page picker. The picker opens a search field: type part of a title or path to narrow the list, then choose a page with the arrow keys and Enter. The view moves to the page and highlights its links. Neighbor titles appear where space allows. Other pages stay visible in the background. The movement is skipped when your device requests reduced motion. Paths distinguish pages with the same title.
- On sites with [tags](Tags.md), choose a tag behind the funnel icon at the right end of the bar above the graph to show only the pages with that tag. While a tag is active, the funnel is filled and its tooltip names the tag. The tag picker filters its list while you type, like the page picker. If the selected page lacks the tag, the best connected page with it is selected instead, and **Back** returns to the earlier one. Choose **All tags** to show every page again.
- The ring icon under **Enter fullscreen**, in the top corner of the graph, sets how much of the site appears; a globe stands for the whole site and one to three rings for the steps around the page. **Whole site** shows every page. **Neighbors** shows the selected page and the pages one link step away, and **2 steps away** or **3 steps away** reach further. Once a neighborhood holds a dozen pages or more, its sections gather in clouds as in the whole site, with the section of the selected page in the middle.
- Choose **Back** to retrace your page selections, one at a time. Each step restores the earlier page, zoom, pan, viewing angle, flat or 3D view, tag, and how much of the site appears. This history lasts until you leave or reload the page.
- Right-click a page, press and hold it on a touch screen, or press Shift+F10 for the selected page to open its menu. The menu opens the page, explores the graph from it, and lists its connected pages; with many connections, a filter field narrows the list.
- The corner of the graph shows how many pages are visible, such as **4 of 66 pages** while a tag or the neighborhood limits the view.
- Drag a page to move it. Its connected pages follow on elastic links, so you can pull a cluster apart to see how it hangs together. The layout returns when you choose another page or switch views.
- Double-click a page to open it.
- In the flat view, drag the background to pan the whole graph. Scroll over the graph to zoom, or use **+** and **−** in the corner of the graph. **Fit** below them, or a double-click on the background, brings all visible pages back into view.
- **Back** appears in the bottom corner of the graph, above the page count, once you have explored. It names what it returns to, such as the page before, **Whole site** or **All tags**. Choose **Enter fullscreen** in the top corner of the graph to fill the window. Press Escape or choose **Exit fullscreen** to return. Your selection and view carry over between sizes.
- With keyboard focus on the graph, use the arrow keys to orbit in 3D or pan in the flat view and + or − to zoom. Tab to the link below to open the selection.

## 3D and flat view

Both views group pages into softly colored clouds. Every symbol represents a page, and only the selected page glows. Only the selected page, its neighbors and the pages with many links show their names; hover over a symbol to see any other name. Symbols shrink as you zoom out and grow as you zoom in, so a distant view stays a fine pattern. An outline in the legend identifies the selected section. Colored lines stay within a section, and curved lines connect different sections. Select a page to highlight its direct links. You can also hover over a symbol to trace its links and show the names of the pages at their ends without changing the selection.

The graph opens in 3D to show how sections connect in space. MDU positions pages along three axes using their folders and links. Nearby symbols appear larger. Select a page to center it and highlight its connections, then drag the background or use the arrow keys to orbit around it. Release a drag with a flick and the galaxy keeps turning until it slows to a stop. Zoom moves toward the selected page. Choose **Fit** after rotating if pages move out of view. **Neighbors** and the step settings work in both views.

Hold Shift while dragging or using the arrow keys to pan in 3D, or drag with the middle mouse button. The middle button pans in the flat view too, even over a page. On a touchscreen, turn on **Pan** above the zoom buttons and drag. The toggle works with a mouse and keyboard too. Turn it off to orbit again. The galaxy always turns around the middle of the view: panning carries the pivot along, and a faint dot marks it while you turn or pan. Choosing a page or a group moves the pivot there, and **Fit** returns it to the selected page.

Choose **2D**, under the ring icon in the top corner of the graph, for a calm overview in which nothing overlaps and every label stays readable. The galaxy tilts down into a flat map, and choosing **3D**, the same button, tilts it back up. To share a link that starts flat, append `?graph=2d` to the page URL before any fragment, for example `Guide.html?graph=2d`. This opens every graph on that page in the flat view.

## What appears

MDU builds the graph from site Markdown pages and relative Markdown links, including links to folders with a README. A line connects two pages if either links to the other. Repeated links and fragments share one connection. Self-links, images, external URLs, generated navigation and missing targets add no lines. Pages without connections still appear in the site view.

The interactive view needs JavaScript and the local assets from `mdu render` or `mdu serve`. Dense graphs hide overlapping labels. Try the picker and **Neighbors** to explore large sites.

See also [Navigation](Navigation.md) and [Tags](Tags.md).
