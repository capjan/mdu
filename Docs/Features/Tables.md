# Tables

MDU renders GitHub-style pipe tables. Wide tables scroll horizontally on small screens instead of breaking the layout.

## Basic table

Separate columns with `|` and the header from the body with a row of dashes:

```markdown title="Markdown"
| Command      | Purpose                    | Output        |
| ------------ | -------------------------- | ------------- |
| `mdu lint`   | Check Markdown files       | Lint results  |
| `mdu serve`  | Preview documentation      | Local website |
| `mdu render` | Build static documentation | HTML files    |
```

| Command      | Purpose                    | Output        |
| ------------ | -------------------------- | ------------- |
| `mdu lint`   | Check Markdown files       | Lint results  |
| `mdu serve`  | Preview documentation      | Local website |
| `mdu render` | Build static documentation | HTML files    |

## Column alignment

Colons in the separator row align a column left, center, or right:

```markdown title="Markdown"
| Left aligned | Center aligned | Right aligned |
| :----------- | :------------: | ------------: |
| Markdown     | Markdown       | Markdown      |
| Short text   | Centered text  | 123.45        |
```

| Left aligned | Center aligned | Right aligned |
| :----------- | :------------: | ------------: |
| Markdown     | Markdown       | Markdown      |
| Short text   | Centered text  | 123.45        |

## Formatting inside cells

Cells can contain inline Markdown such as emphasis, code, links, icons, and keyboard keys:

```markdown title="Markdown"
| Feature  | Example                          |
| -------- | -------------------------------- |
| Emphasis | **Important** and *helpful*      |
| Code     | `mdu render`                     |
| Link     | [GitHub](https://github.com)     |
| Icon     | :material-check-circle: Done     |
| Keys     | ++ctrl+c++                       |
```

| Feature  | Example                          |
| -------- | -------------------------------- |
| Emphasis | **Important** and *helpful*      |
| Code     | `mdu render`                     |
| Link     | [GitHub](https://github.com)     |
| Icon     | :material-check-circle: Done     |
| Keys     | ++ctrl+c++                       |

## Sortable tables

To let readers sort tables independently, enable sorting in `mdu.yml`. Set the locale to match the numbers in your Markdown. For example, use `de-DE` for decimal commas.

```yaml title="mdu.yml"
content:
  tables:
    sortable: true
    locale: de-DE
```

Keep using ordinary Markdown tables. Put units in the heading so the cells contain just numbers.

```markdown
| Drive | Capacity (GB) |
| ----- | ------------: |
| A01   |        128,00 |
| A02   |          7,10 |
| A03   |           7,9 |
| A04   |             – |
```

Click **Capacity (GB)** or press ++enter++ or ++space++ on the focused heading. The first sort gives `7,10 → 7,9 → 128,00 → –`. Activate the heading again to reverse the order. The arrow shows the direction. Empty cells and dashes (`-`, `–`, `—`) stay last in both directions.

On narrow screens each row becomes a card. Choose a column and direction above the cards, or select **Original order** to reset the table.

Numeric columns use the configured decimal and grouping separators. ISO dates such as `2026-03-15` sort chronologically. Text uses natural order, so `Drive 2` precedes `Drive 10`. Links, images and formatting move with their rows.

Sorting starts off disabled and applies to Markdown tables with a single header row, at least two body rows and no merged cells. Raw HTML tables stay unchanged. Reloading the page restores the Markdown order. PDF exports and pages viewed without JavaScript keep that order too.
