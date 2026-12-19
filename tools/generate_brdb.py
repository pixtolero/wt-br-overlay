#!/usr/bin/env python3
"""Génère src/WTBrOverlay.App/brdb.json à partir des données de WarThunder-Vehicles-API.

Source : https://wtvehiclesapi.duckdns.org/ (projet Sgambe33/WarThunder-Vehicles-API,
licence GPL-3.0, quota 10 000 requêtes / 72 h : télécharge UNE fois, garde le fichier).

Usage :
    # 1) depuis un export JSON déjà téléchargé (liste d'objets véhicule)
    python tools/generate_brdb.py --input vehicles.json

    # 2) ou directement depuis un endpoint renvoyant cette liste (une seule requête)
    python tools/generate_brdb.py --url https://wtvehiclesapi.duckdns.org/<endpoint>

Options :
    --mode realistic|arcade|simulator   mode de BR à utiliser (défaut : realistic)
    --output PATH                       fichier cible (défaut : src/WTBrOverlay.App/brdb.json)

Le fichier de sortie existant est lu : ses classes (clés de "classes") sont conservées,
leurs min/max sont recalculés quand des véhicules correspondent, et "typical" est gardé.
Les vehicle_type sans classe correspondante sont listés pour que tu les ajoutes à la main.
"""
import argparse
import json
import re
import sys
import urllib.request
from pathlib import Path

DEFAULT_OUTPUT = Path(__file__).resolve().parent.parent / "src" / "WTBrOverlay.App" / "brdb.json"

# Champ de BR par mode : (champ générique, champ "ground" prioritaire s'il est > 0)
BR_FIELDS = {
    "arcade": ("arcade_br", None),
    "realistic": ("realistic_br", "realistic_ground_br"),
    "simulator": ("simulator_br", "simulator_ground_br"),
}


def normalize(s: str) -> str:
    """Même normalisation que BrDatabase.Normalize côté C#."""
    s = (s or "").strip()
    if s.lower().startswith("icon:"):
        s = s[5:]
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", " ", s)
    return s.lower().replace("_", " ").strip()


def load_vehicles(args) -> list:
    if args.input:
        raw = json.loads(Path(args.input).read_text(encoding="utf-8"))
    else:
        req = urllib.request.Request(args.url, headers={"User-Agent": "wt-br-overlay-brdb-generator"})
        with urllib.request.urlopen(req, timeout=60) as resp:
            raw = json.load(resp)

    if isinstance(raw, dict):
        for key in ("vehicles", "items", "results", "data"):
            if isinstance(raw.get(key), list):
                raw = raw[key]
                break
    if not isinstance(raw, list):
        sys.exit("Format inattendu : une liste d'objets véhicule est attendue.")
    return [v for v in raw if isinstance(v, dict)]


def pick_br(vehicle: dict, mode: str):
    base, ground = BR_FIELDS[mode]
    for field in (ground, base):
        if field and isinstance(vehicle.get(field), (int, float)) and vehicle[field] > 0:
            return round(float(vehicle[field]), 1)
    return None


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    src = p.add_mutually_exclusive_group(required=True)
    src.add_argument("--input", help="export JSON local (liste de véhicules)")
    src.add_argument("--url", help="endpoint renvoyant la liste de véhicules")
    p.add_argument("--mode", choices=sorted(BR_FIELDS), default="realistic")
    p.add_argument("--output", default=str(DEFAULT_OUTPUT))
    args = p.parse_args()

    out_path = Path(args.output)
    existing = {}
    if out_path.exists():
        existing = json.loads(out_path.read_text(encoding="utf-8"))
    classes = dict(existing.get("classes", {}))
    class_by_norm = {normalize(k): k for k in classes}

    vehicles_out = {}
    per_class = {}
    unmatched = {}
    skipped = 0

    for v in load_vehicles(args):
        ident = v.get("identifier")
        br = pick_br(v, args.mode)
        if not ident or br is None:
            skipped += 1
            continue

        vehicles_out[ident] = {"br": br, "name": ident}

        vtype = normalize(str(v.get("vehicle_type") or ""))
        if vtype in class_by_norm:
            per_class.setdefault(class_by_norm[vtype], []).append(br)
        elif vtype:
            unmatched[vtype] = unmatched.get(vtype, 0) + 1

    for name, values in per_class.items():
        entry = dict(classes[name])
        entry["min"], entry["max"] = min(values), max(values)
        # "typical" reste celui du fichier ; on le garde dans [min, max]
        typical = entry.get("typical", (entry["min"] + entry["max"]) / 2)
        entry["typical"] = round(min(max(typical, entry["min"]), entry["max"]), 1)
        classes[name] = entry

    result = {
        "version": 2,
        "note": (
            f"Généré par tools/generate_brdb.py (mode {args.mode}) à partir de "
            "WarThunder-Vehicles-API. 'classes' : estimation par classe (typical = valeur affichée "
            "sans véhicule identifié). 'vehicles' : BR exact par identifiant de véhicule."
        ),
        "classes": classes,
        "vehicles": dict(sorted(vehicles_out.items())),
    }
    out_path.write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    print(f"{len(vehicles_out)} véhicules écrits dans {out_path} ({skipped} ignorés sans BR/identifiant)")
    print(f"Classes mises à jour : {len(per_class)}/{len(classes)}")
    if unmatched:
        print("vehicle_type sans classe correspondante (à ajouter dans 'classes' si utile) :")
        for k, n in sorted(unmatched.items(), key=lambda kv: -kv[1]):
            print(f"  - {k!r} ({n} véhicules)")


if __name__ == "__main__":
    main()
