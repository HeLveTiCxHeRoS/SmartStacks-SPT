"""Read-only inspection: report Smart Stacks items that must be split before uninstall."""
import argparse
import json
from pathlib import Path

def find_stacks(value, selected):
    if isinstance(value, dict):
        template = value.get("_tpl")
        update = value.get("upd")
        if isinstance(template, str) and template in selected and isinstance(update, dict):
            count = update.get("StackObjectsCount", 1)
            if isinstance(count, (float, int)) and count > 1:
                yield (value.get("_id", "?"), template, selected[template], count)
        for child in value.values():
            yield from find_stacks(child, selected)
    elif isinstance(value, list):
        for child in value:
            yield from find_stacks(child, selected)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("profile", type=Path, help="Path to a backed-up SPT JSON profile")
    parser.add_argument("--config", type=Path, required=True, help="Original Smart Stacks config.json")
    args = parser.parse_args()
    config = json.loads(args.config.read_text(encoding="utf-8-sig"))
    entries = [entry for category in config["Categories"] for entry in category["Items"]]
    entries.extend(config.get("CustomItems", []))
    selected = {entry["TemplateId"]:entry["Name"] for entry in entries}
    profile = json.loads(args.profile.read_text(encoding="utf-8-sig"))
    stacks = list(find_stacks(profile, selected))
    for item_id, template, name, count in stacks:
        print(f"{name}: count={count}, item={item_id}, template={template}")
    print(f"Found {len(stacks)} configured stacks with count > 1.")
    print("This tool does not modify profiles or resolve pending raid, mail or flea actions.")
    return 1 if stacks else 0

if __name__ == "__main__":
    raise SystemExit(main())

