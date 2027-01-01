import json
import os
from pathlib import Path
import unittest

root = Path(__file__).resolve().parents[1]
database = Path(os.environ.get("SPT_ROOT", r"C:\SPT")) / "SPT_Runtime/SPT_Data/database"

class ConfigContract(unittest.TestCase):
    def test_whitelist(self):
        config = json.loads((root / "server" / "config.json").read_text(encoding="utf-8-sig"))
        items = json.loads((database / "templates" / "items.json").read_text(encoding="utf-8-sig"))
        names = json.loads((database / "locales" / "global" / "en.json").read_text(encoding="utf-8-sig"))
        entries = [entry for cat in config["Categories"] for entry in cat["Items"]]
        self.assertEqual(len(entries), 66)
        self.assertEqual(next(x for x in entries if x["Name"] == "Aramid fiber fabric")["StackSize"], 3)
        self.assertEqual(next(x for x in entries if x["Name"] == "Rechargeable battery")["StackSize"], 10)
        self.assertEqual(len({entry["TemplateId"] for entry in entries}), len(entries))
        self.assertEqual(next(x for x in entries if x["Name"] == "Screw nuts")["StackSize"], 10)
        self.assertEqual(next(x for x in entries if x["Name"] == "Physical Bitcoin")["StackSize"], 5)
        for entry in entries:
            item = items[entry["TemplateId"]]
            self.assertEqual(names[entry["TemplateId"] + " Name"], entry["Name"])
            self.assertFalse(item["_props"].get("QuestItem", False))
            self.assertEqual(item["_props"]["StackMaxSize"], 1)
            self.assertGreater(entry["StackSize"], 1)

if __name__ == "__main__":
    unittest.main()
