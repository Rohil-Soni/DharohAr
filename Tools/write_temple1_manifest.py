"""Writes the bundled sample manifest for temple1 (placeholder content).

Usage: python3 Tools/write_temple1_manifest.py
Re-run after replacing any chunk file so sha256/bytes stay right
(or use DharohAR > Update Manifest Hashes in the Unity menu).
"""
import hashlib
import math
import json
from pathlib import Path

SITE = Path("Assets/StreamingAssets/Sites/temple1")

# Test location: set CENTER to a place you can walk to, then re-run this script.
# POIs are placed around it by metre offsets (north, east) so they don't all trigger at once.
CENTER = (0.0, 0.0)
POI_OFFSETS_M = {"gate": (-45, 0), "shrine": (0, 0), "pillars": (20, 30), "roof": (40, -10)}

# Ram Janmabhoomi Mandir model, split by Tools/convert_obj_chunks.py. Model space: entrance at +Z,
# about 4.8 x 3.2 x 7.4 units. Distances are model-space metres (12 ≈ a tabletop model seen from ~60 cm).
CHUNKS = [
    ("base", "RamMandir_base", 0, -1),
    ("main", "RamMandir_main", 1, -1),
    ("spire", "RamMandir_spire", 2, -1),
    ("detail_fl", "RamMandir_detail_fl", 3, 12),
    ("detail_fr", "RamMandir_detail_fr", 3, 12),
    ("detail_bl", "RamMandir_detail_bl", 3, 12),
    ("detail_br", "RamMandir_detail_br", 3, 12),
]


def chunk_list():
    out = []
    for cid, name, prio, dist in CHUNKS:
        rel = f"chunks/{name}.glb"
        data = (SITE / rel).read_bytes()
        out.append({"id": cid, "path": rel, "sha256": hashlib.sha256(data).hexdigest(),
                    "bytes": len(data), "priority": prio, "loadDistance": dist})
    return out


P = "[placeholder] "


def geo(poi_id):
    north, east = POI_OFFSETS_M[poi_id]
    lat = CENTER[0] + north / 6371008.8 * 180 / math.pi
    lng = CENTER[1] + east / (6371008.8 * math.cos(math.radians(CENTER[0]))) * 180 / math.pi
    return {"lat": round(lat, 7), "lng": round(lng, 7)}


def quiz(q_en, q_hi, opts_en, opts_hi, answer, exp_en, exp_hi):
    return {"q": {"en": P + q_en, "hi": P + q_hi}, "options": {"en": opts_en, "hi": opts_hi},
            "answerIndex": answer, "explanation": {"en": P + exp_en, "hi": P + exp_hi}}


manifest = {
    "id": "temple1",
    "version": 1,
    "name": {"en": "Temple 1", "hi": "मंदिर 1"},
    "description": {"en": P + "A sample stone temple used to test the app.",
                    "hi": P + "ऐप जाँचने के लिए एक नमूना पत्थर का मंदिर।"},
    "location": {"lat": CENTER[0], "lng": CENTER[1], "radius_m": 150},
    "model": {
        "scale": 0.05,
        "defaultEra": "today",
        "eras": [
            {"id": "today", "label": {"en": "Today", "hi": "आज"}, "yearLabel": {"en": "2025", "hi": "2025"},
             "source": {"en": P + "Survey photographs, 2025.", "hi": P + "सर्वेक्षण तस्वीरें, 2025।"},
             "chunks": chunk_list()},
            {"id": "restored", "label": {"en": "Restored", "hi": "पुनर्निर्मित"},
             "yearLabel": {"en": "c. 1500 CE", "hi": "लगभग 1500 ई."},
             "source": {"en": P + "Cite the restoration study here.", "hi": P + "यहाँ पुनर्निर्माण अध्ययन का स्रोत लिखें।"},
             "tint": [1.0, 0.93, 0.8], "chunks": chunk_list()},
            {"id": "original", "label": {"en": "Original colours", "hi": "मूल रंग"},
             "yearLabel": {"en": "c. 1200 CE", "hi": "लगभग 1200 ई."},
             "source": {"en": P + "Cite the pigment analysis here.", "hi": P + "यहाँ रंग विश्लेषण का स्रोत लिखें।"},
             "tint": [1.0, 0.55, 0.45], "chunks": chunk_list()},
        ],
    },
    "pois": [
        {"id": "gate", "title": {"en": "Main gate", "hi": "मुख्य द्वार"},
         "text": {"en": P + "The main gate faces east, so the first light of the day falls on the shrine.",
                  "hi": P + "मुख्य द्वार पूर्व की ओर है, इसलिए सुबह की पहली रोशनी गर्भगृह पर पड़ती है।"},
         "modelPosition": [0.0, 0.75, 2.7], "geo": geo("gate"), "arriveRadius_m": 15,
         "quiz": [quiz("Which direction does the main gate face?", "मुख्य द्वार किस दिशा की ओर है?",
                       ["East", "West", "North", "South"], ["पूर्व", "पश्चिम", "उत्तर", "दक्षिण"], 0,
                       "It faces east, towards the sunrise.", "यह पूर्व की ओर, सूर्योदय की दिशा में है।")]},
        {"id": "shrine", "title": {"en": "Inner shrine", "hi": "गर्भगृह"},
         "text": {"en": P + "The inner shrine is the heart of the temple, built from large sandstone blocks.",
                  "hi": P + "गर्भगृह मंदिर का हृदय है, जो बड़े बलुआ पत्थर के खंडों से बना है।"},
         "modelPosition": [0.0, 1.6, -1.9], "geo": geo("shrine"), "arriveRadius_m": 12,
         "quiz": [quiz("What stone is the inner shrine made of?", "गर्भगृह किस पत्थर से बना है?",
                       ["Marble", "Sandstone", "Granite", "Brick"], ["संगमरमर", "बलुआ पत्थर", "ग्रेनाइट", "ईंट"], 1,
                       "Large sandstone blocks.", "बड़े बलुआ पत्थर के खंड।")]},
        {"id": "pillars", "title": {"en": "Pillared hall", "hi": "स्तंभ मंडप"},
         "text": {"en": P + "Four carved pillars hold up the hall around the shrine.",
                  "hi": P + "चार नक्काशीदार स्तंभ गर्भगृह के चारों ओर के मंडप को थामे हुए हैं।"},
         "modelPosition": [1.3, 1.0, 0.5], "geo": geo("pillars"), "arriveRadius_m": 12,
         "quiz": [quiz("How many pillars hold up the hall?", "मंडप को कितने स्तंभ थामे हुए हैं?",
                       ["Two", "Four", "Six", "Eight"], ["दो", "चार", "छह", "आठ"], 1,
                       "There are four pillars.", "चार स्तंभ हैं।")]},
        {"id": "roof", "title": {"en": "Roof and spire", "hi": "छत और शिखर"},
         "text": {"en": P + "The stepped spire rises above the shrine and can be seen from far away.",
                  "hi": P + "सीढ़ीदार शिखर गर्भगृह के ऊपर उठता है और दूर से दिखाई देता है।"},
         "modelPosition": [0.0, 3.4, -2.56], "geo": geo("roof"), "arriveRadius_m": 15},
    ],
    "trails": [
        {"id": "highlights", "title": {"en": "Highlights", "hi": "मुख्य आकर्षण"},
         "poiIds": ["gate", "shrine", "pillars", "roof"], "badge": "explorer"},
    ],
}

if __name__ == "__main__":
    out = SITE / "manifest.json"
    out.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(out)
