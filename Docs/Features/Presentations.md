---
title: Presentations
layout: slides
slides:
  width: 1920
  height: 1080
---

# Presentations

Write a slide deck in Markdown and publish it alongside your documentation.

[MDU features](README.md)

> [!SPEAKER]
> **Open the presenter view** with ++s++.
>
> - The window shows the current slide, a preview, and a clock.
>   - Advance from either window to move both views.

---

## Write a deck

Set `layout: slides` in the front matter. Add `---` on its own line with a blank line on each side to start the next slide.

```markdown
First slide

---

Second slide
```

The canvas defaults to 1920 × 1080 and scales to fit the window. Set `slides.width` and `slides.height` to change its dimensions.

---

## Present

| Keys | Action |
| --- | --- |
| ++right++, ++down++, ++page-down++, ++space++ | Next slide |
| ++left++, ++up++, ++page-up++, ++shift+space++ | Previous slide |
| ++option+left++ or ++option+up++ | Back five slides |
| ++option+right++ or ++option+down++ | Forward five slides |
| ++home++, ++cmd+left++, ++cmd+up++ | First slide |
| ++end++, ++cmd+right++, ++cmd+down++ | Last slide |
| ++f++ | Toggle fullscreen |
| ++s++ | Open presenter view |
| ++p++ | Show or hide the controls bar |
| ++b++ or `.` | Toggle a blank screen in the current theme |

Open [slide 3](#/3) directly using its URL fragment.

> [!SPEAKER]
> **Try a presentation remote.** Most remotes send Page Up and Page Down or the up and down arrow keys.

---

## What goes on a slide?

- One main point in the title
- A short list of supporting points
- One example the audience can remember
- Extra detail in the speaker notes

---

## From draft to presentation

1. Draft a title and three talking points.
2. Put each talking point on its own slide.
3. Rehearse in the presenter view.
4. Publish the deck alongside the documentation.

---

## Publish

- Preview with `mdu serve` and publish with `mdu render`.
- Use **Download slides as PDF** in the controls bar to save one PDF page per slide.
- Use local assets to present offline. The deck inherits the site theme.
- Check every slide in the preview. A message appears when content extends beyond the canvas.

Add speaker notes with a top-level `> [!SPEAKER]` block. Notes are available in the presenter view and in the published HTML source.

> [!TIP]
> Use the same Markdown callouts and static diagrams you use in documentation.

Set `slides.logo: false` in the deck's front matter to hide the site logo. The PDF uses the local light-theme SVG logo when configured.

---

## Hide the controls bar

Click **×** in the controls bar to hide it, or press ++p++ to show or hide it. You can still navigate with the keyboard.

Set `slides.progress` to `false` in the deck's front matter to start with the bar hidden.

```yaml
layout: slides
slides:
  progress: false
```

---

## Build times fell from 82 to 54 seconds

```mermaid
xychart
    x-axis ["Sprint 1", "Sprint 2", "Sprint 3", "Sprint 4", "Sprint 5"]
    y-axis "Seconds" 0 --> 100
    line [82, 71, 76, 63, 54]
    click s1p5 href "Diagrams.md#xy-charts"
```

> [!SPEAKER]
> Select the last data point to open the XY chart reference.

---

## Export from the command line

```sh
mdu pdf Docs Presentations.pdf --page Features/Presentations.md
```

The export uses one page per slide at the deck's aspect ratio. Speaker notes stay in the presenter view.

Set `slides.pdf: false` in the deck's front matter to skip the automatic PDF download. The command above still works.
