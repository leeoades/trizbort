# Draws the colour-palette mockups (palette-mockups.html) as pictures, one per mockup, into this folder.
# Needs Playwright for Python and Chrome or Chromium:  python3 shoot.py [path to chrome]
import asyncio
import pathlib
import sys

from playwright.async_api import async_playwright

HERE = pathlib.Path(__file__).resolve().parent
SHOTS = ['picker', 'add', 'swatch-menu', 'shades', 'settings', 'gallery', 'linked', 'remove']


async def main():
    async with async_playwright() as p:
        options = {'executable_path': sys.argv[1]} if len(sys.argv) > 1 else {}
        browser = await p.chromium.launch(**options)
        page = await browser.new_page(viewport={'width': 1700, 'height': 2400}, device_scale_factor=1)
        await page.goto((HERE / 'palette-mockups.html').as_uri())
        await page.wait_for_timeout(300)
        for shot in SHOTS:
            await (await page.query_selector('#' + shot)).screenshot(path=str(HERE / f'palette-{shot}.png'))
        await browser.close()


asyncio.run(main())
