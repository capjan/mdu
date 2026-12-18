---
navigation.order: 1
---

# GitHub

The [mdu GitHub Pages Action](https://github.com/capjan/mdu-action) renders your documentation and publishes it to GitHub Pages using the Docker image.

1. In your repository, open **Settings → Pages** and set **Build and deployment → Source** to **GitHub Actions**.
2. Add this workflow. It publishes on the first push of the workflow to `main`, then whenever the workflow or `docs/` changes. You can also use **Actions → Publish docs → Run workflow**.

```yaml title=".github/workflows/publish.yml"
name: Publish docs

on:
  workflow_dispatch:
  push:
    branches: [main]
    paths:
      - 'docs/**'
      - '.github/workflows/publish.yml'

permissions:
  contents: read
  pages: write
  id-token: write

jobs:
  publish:
    runs-on: ubuntu-latest
    environment:
      name: github-pages
    steps:
      - uses: capjan/mdu-action@v1
```

The job must run on a Linux runner with Docker installed; GitHub-hosted `ubuntu-latest` runners meet this requirement.

[Action inputs and details](https://github.com/capjan/mdu-action#readme)
