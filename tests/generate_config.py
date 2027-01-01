"""Developer-only helper: regenerate the default config and candidate list using local SPT assets."""
import json
import os
from pathlib import Path

root = Path(__file__).resolve().parents[1]
database = Path(os.environ.get("SPT_ROOT", r"C:\SPT")) / "SPT_Runtime/SPT_Data/database"
items = json.loads((database / "templates/items.json").read_text(encoding="utf-8-sig"))
names = json.loads((database / "locales/global/en.json").read_text(encoding="utf-8-sig"))

categories = {
    'Building materials': {
        '57347c77245977448d35f6e2': 10,
        '57347c5b245977448d35f6e1': 10,
        '59e35ef086f7741777737012': 3,
        '590c31c586f774245e3141b2': 3,
        '5734795124597738002c6176': 5,
        '57347c1124597737fb1379e3': 3,
        '5e2af29386f7746d4159f077': 3,
        '61bf7b6302b3924be92fa8c3': 3,
        '59e366c186f7741778269d85': 5,
        '5d1b39a386f774252339976f': 3,
    },
    'Electronics': {
        '5672cb124bdc2d1a0f8b4568': 10,
        '5672cb304bdc2dc2088b456a': 4,
        '5e2aedd986f7746d404f3aa4': 4,
        '590a3c0a86f774385a33c450': 5,
        '5c06782b86f77426df5407d2': 10,
        '57347baf24597738002c6178': 5,
        '573477e124597737dd42e191': 5,
        '590a391c86f774385a33c404': 5,
        '5c06779c86f77426e00dd782': 3,
        '6389c70ca33d8c4cdf4932c6': 5,
        '57347cd0245977445a2d6ff1': 10,
        '5909e99886f7740c983b9984': 10,
        '590a3b0486f7743954552bdb': 3,
    },
    'Valuables': {
        '5734758f24597738025ee253': 5,
        '573474f924597738002c6174': 5,
        '5d235a5986f77443f6329bc6': 10,
        '59faff1d86f7746c51718c9c': 5,
        '590c621186f774138d11ea29': 5,
        '590c392f86f77444754deb29': 3,
    },
    'Everyday items': {
        '573476d324597737da2adc13': 5,
        '573475fb24597737fb1379e1': 5,
        '5734770f24597738025ee254': 5,
        '573476f124597737e04bf328': 5,
        '56742c284bdc2d98058b456d': 5,
        '5e2af37686f774755a234b65': 5,
        '56742c2e4bdc2d95058b456d': 5,
        '57347b8b24597737dd42e192': 10,
        '5e2af2bc86f7746d3f3c33fc': 10,
        '5c13cd2486f774072c757944': 3,
        '57347c93245977448d35f6e3': 3,
        '5d4041f086f7743cac3f22a7': 3,
        '5d1b3f2d86f774253763b735': 5,
        '61bf83814088ec1a363d7097': 3,
    },
}

extra_categories = {
    'Electronics': {
        '590a358486f77429692b2790': 10,
        '6389c7750ef44505c87f5996': 5,
        '5d1b313086f77425227d1678': 5,
        '5734779624597737e04bf329': 3,
        '590c37d286f77443be3d7827': 3,
        '5af0561e86f7745f5f3ad6ac': 3,
        '5d1b392c86f77425243e98fe': 3,
    },
    'Building materials': {
        '5e2af4d286f7746d4159f07a': 3,
        '5e2af41e86f774755a234b67': 3,
        '5e2af47786f7746d404f3aaa': 3,
        '5e2af4a786f7746d3f3c3400': 3,
        '5e2af22086f7746d3f3c33fa': 5,
    },
    'Everyday items': {
        '5c13cef886f774072e618e82': 4,
        '590c5bbd86f774785762df04': 3,
        '590a373286f774287540368b': 3,
        '590c2d8786f774245b1f03f3': 3,
    },
    'Medical supplies': {
        '59e3606886f77417674759a5': 2,
        '59e361e886f774176c10a2a5': 3,
        '5b4335ba86f7744d2837a264': 3,
        '619cc01e0a7c3a1a2731940c': 2,
    },
    'Valuables': {
        '5f745ee30acaeb0d490d8c5b': 10,
        '5bc9bdb8d4351e003562b8a1': 5,
        '6656560053eaaa7a23349c86': 3,
    },
}

for category, entries in extra_categories.items():
    categories.setdefault(category, {}).update(entries)

# Only ordinary cigarette packs in the household barter category are discovered.
for item_id, item in items.items():
    if (
        item.get("_parent") == "57864c322459775490116fbf"
        and "cigarette" in names.get(item_id + " Name", "").lower()
        and not item.get("_props", {}).get("QuestItem")
    ):
        categories["Everyday items"][item_id] = 5

config = {
    "Enabled": True,
    "DebugLogging": False,
    "GlobalMultiplier": 1.0,
    "Categories": [],
    "CustomItems": [],
}
for category, entries in categories.items():
    group = {"Name": category, "Enabled": True, "Items": []}
    for item_id, limit in entries.items():
        group["Items"].append({
            "TemplateId": item_id,
            "Name": names[item_id + " Name"],
            "Enabled": True,
            "StackSize": limit,
        })
    config["Categories"].append(group)

(root / "server/config.json").write_text(
    json.dumps(config, indent=2) + "\n", encoding="utf-8"
)

selected = {item_id for entries in categories.values() for item_id in entries}
parents = {items[item_id]["_parent"] for item_id in selected}
lines = [
    "# Additional candidates (not enabled)",
    "",
    "Review individually before adding. Items with resource/quest/structural properties excluded by initial filter.",
    "",
    "| Item | Item ID | Size | Unit weight (kg) |",
    "|---|---|---|---:|",
]
excluded_properties = (
    "MaxResource", "Resource", "MaxDurability", "Durability", "MaxHpResource",
    "MaxRepairResource", "Grids", "Slots", "StackSlots", "QuestConditions",
)
for item_id, item in sorted(items.items(), key=lambda pair: names.get(pair[0] + " Name", "")):
    properties = item.get("_props", {})
    name = names.get(item_id + " Name", "")
    if (
        item_id in selected
        or item.get("_parent") not in parents
        or item.get("_type") != "Item"
        or not name
        or properties.get("QuestItem")
        or properties.get("StackMaxSize") != 1
        or properties.get("Width", 0) != 1
        or properties.get("Height", 0) != 1
        or properties.get("Weight", 0) > 0.5
        or any(properties.get(key) for key in excluded_properties)
    ):
        continue
    lines.append(f"| {name} | {item_id} | 1\u00d71 | {properties.get('Weight', 0)} |")

(root / "docs/candidates.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
print(f"Configured {len(selected)} exact templates; {len(lines) - 6} unapproved candidates")
