import requests
from bs4 import BeautifulSoup
import urllib.parse
import re


def fetch_pure_bible_text(reference: str, version: str = "ESV") -> str:
    encoded_ref = urllib.parse.quote(reference)
    url = (
        f"https://www.biblegateway.com/passage/?search={encoded_ref}&version={version}"
    )

    headers = {
        "User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36"
    }

    try:
        response = requests.get(url, headers=headers)
        response.raise_for_status()

        soup = BeautifulSoup(response.text, "html.parser")
        passage_container = soup.find("div", class_="passage-content")

        if not passage_container:
            return "Passage not found."

        # Blacklist of junk elements
        unwanted_selectors = [
            "h1", "h2", "h3", "h4", "h5", "h6",  # Section headings
            ".versenum", ".chapternum",          # Verse and chapter numbers
            ".crossreference", ".footnote", ".footnotes",  # Inline study notes
            ".crossrefs",                        # Bottom cross-reference list
            ".passage-bottom",                   # Bottom UI wrapper
            ".passage-other-trans",              # "in all English translations"
            ".indent-1-breaks", ".indent-2-breaks",  # Non-breaking space fillers
            "a",                                 # Hyperlinks
        ]

        for selector in unwanted_selectors:
            for element in passage_container.select(selector):
                element.decompose()

        # 1. Mark poetic indents (matches classes like "indent-1", "indent-2", etc.)
        for indented in passage_container.find_all(
            class_=re.compile(r"^indent-\d+$")
        ):
            indented.insert_before("<indent>")

        # 2. Replace <br> tags with <newline>
        for br in passage_container.find_all("br"):
            br.replace_with("<newline>")

        # 3. Mark paragraph/stanza boundaries with <newline>
        for p in passage_container.find_all("p"):
            p.insert_before("<newline>")

        # Extract text
        raw_text = passage_container.get_text(separator=" ")

        # Clean up regular whitespace and leftover footnote brackets
        clean_text = re.sub(r"\s+", " ", raw_text).strip()
        clean_text = re.sub(r"\[\s*[a-zA-Z]?\s*\]", "", clean_text)

        # Clean up spaces around custom tags
        clean_text = re.sub(r"\s*<newline>\s*", "<newline>", clean_text)
        clean_text = re.sub(r"\s*<indent>\s*", "<indent>", clean_text)

        # Collapse duplicate consecutive <newline> tags into one
        clean_text = re.sub(r"(<newline>)+", "<newline>", clean_text)

        # Remove any leading or trailing <newline>
        clean_text = re.sub(r"^<newline>|<newline>$", "", clean_text)

        return clean_text.strip()

    except requests.exceptions.RequestException as e:
        return f"Error: {e}"