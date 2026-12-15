---
title: Presentations
layout: slides
slides:
  width: 1920
  height: 1080
---

# Presentations

Write, present, and share a slide deck from one Markdown file.

[MDU features](README.md)

> [!SPEAKER]
> **Open the presenter view** with ++s++.
>
> - The window shows the current slide, a preview, and a clock.
>   - Advance from either window to move both views.

---

## Write a deck

Set `layout: slides` in the front matter. Separate slides with `---` and a blank line on either side.

```markdown
First slide

---

Second slide
```

Default canvas: **1920 × 1080**. Set `slides.width` and `slides.height` for a custom size.

---

## Present

| Keys | Action |
| --- | --- |
| ++right++, ++down++, ++page-down++, ++space++ | Next slide |
| ++left++, ++up++, ++page-up++, ++shift+space++ | Previous slide |
| ++option+left++ / ++option+right++ | Jump back / forward five slides |
| ++cmd+left++ / ++cmd+right++ | Jump to first / last slide |
| ++f++ | Toggle fullscreen |
| ++s++ | Open presenter view |
| ++p++ | Show or hide the controls bar |
| ++b++ or `.` | Toggle a blank screen in the current theme |

> [!SPEAKER]
> **Try a presentation remote.** Most remotes send Page Up and Page Down or the up and down arrow keys.
> Up and Down also work with Option and Cmd. Home and End go to the first and last slide.
> To share a specific slide, copy its URL with the slide number, as in [slide 3](#/3).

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

- **Preview** with `mdu serve`.
- **Publish** with `mdu render`.
- **Share** with **Download slides as PDF**.

**Speaker notes remain readable in the published HTML source.** Keep sensitive information out of them.

> [!SPEAKER]
> Check the preview for slides that overflow. Local assets let you present offline.
>
> Write notes in a top-level `> [!SPEAKER]` block. They appear in presenter view.
>
> Set `slides.logo: false` to hide the logo. The PDF uses the local light-theme SVG logo when configured.

[MDU publishing guide](../Publish/README.md)

---

## Hide the controls bar

Press ++p++ to toggle the controls. Click **×** to hide them.

To start with the controls hidden, set:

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

One PDF page per slide, in the deck's aspect ratio.

Set `slides.pdf: false` to disable the automatic download.
