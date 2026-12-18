# ⛽ FuelVR (for GTAXVR)

**FuelVR** is a lightweight, immersive fuel and refueling mod for **Grand Theft Auto V**, built specifically for VR gameplay with **GTAXVR** (R.E.A.L. VR Mod + 6DoF).

It synchronizes your vehicle's physical dashboard fuel needle, adds 27 working gas stations across Los Santos & Blaine County, allows manual refueling with a Jerry Can on foot, and includes an unobtrusive, on-demand VR HUD.

---

## ✨ Features

* **Dynamic Fuel Consumption:** Consumes fuel based on speed, high RPM (`> 0.85`), and fuel tank damage (bullet leaks when `PetrolTankHealth < 650`). Zero fuel drain while parked or idling.
* **Smart Vehicle Filtering:** Automatically excludes bicycles, trains, and 20+ electric vehicles (Voltic, Raiden, Cyclone, Neon, Tezeract, etc.).
* **Physical Dashboard + On-Demand VR HUD:**
  * Updates the vehicle's physical dashboard fuel gauge in real time.
  * Displays a clean, color-coded subtitle counter (`FUEL: %`) for 3 seconds on demand so your VR field of view stays clutter-free.
* **Two Ways to Refuel:**
  * **Gas Stations (27 locations):** Marked with a Jerry Can icon on the radar. Pull up to any pump and hold **L3** (inside vehicle) or **A / Cross** (on foot) to refuel ($1.50 per 1%, billed when releasing the button or reaching 100%).
  * **Jerry Can Refueling:** Equip a Jerry Can (`WEAPON_PETROLCAN`) near your vehicle and hold **A / Cross** to pour fuel into the tank (up to +40% per full can).
* **Engine Cutout:** When fuel hits `0%`, the engine shuts off until you refuel.
* **Bilingual Support (`EN` / `ES`):** Switch on-screen prompts between English and Spanish in `FuelVR.ini`.

---

## 🛠️ Requirements & Installation

### Requirements
* **Grand Theft Auto V** (PC)
* **GTAXVR** (or any VR/flat setup running ScriptHookVDotNet)
* **ScriptHookV**
* **ScriptHookVDotNet** (v3)

### Installation
1. Download the latest `FuelVR_v1.0.0.zip` from the [**Releases**](../../releases) page.
2. Extract `FuelVR.dll` and `FuelVR.ini` into your `Grand Theft Auto V/scripts/` folder.
3. *(Optional)* Open `FuelVR.ini` to customize fuel consumption, prices, distances, HUD color thresholds, language (`EN`/`ES`), or button bindings.

---

## 🎮 Default Controls (Quest 3 / Xbox / PlayStation)

| Action | Quest 3 (GTAXVR) | Xbox / PlayStation | `.ini` Control ID |
| :--- | :--- | :--- | :--- |
| **Refuel at Pump (In Vehicle)** | Hold **L3** | Hold **L3** | `86` (`INPUT_VEH_HORN`) |
| **Refuel at Pump (On Foot)** | Hold **A** | Hold **A / Cross** | `22` (`INPUT_JUMP`) |
| **Refuel with Jerry Can** | Hold **A** (near vehicle) | Hold **A / Cross** | `22` (`INPUT_JUMP`) |
| **Check Fuel HUD (3s)** | **L-Thumbrest + R-Stick Down** | **D-Pad Down** | `48` (`INPUT_HUD_SPECIAL`) |

---

## ⚙️ Configuration (`FuelVR.ini`)

All parameters can be tweaked without recompiling:
* `[General]`: Enable/disable mod, toggle gas station map blips, set language (`EN` or `ES`).
* `[Consumption]`: Adjust `SpeedDivisor`, `ConsumptionMultiplier`, `HighRpmMultiplier`, `LeakDrainPerSecond`, and initial spawn fuel range (`25%–85%`).
* `[Refuel]`: Adjust pump/vehicle interaction radius, refueling speed (`%/sec`), price per percent, Jerry Can capacity bonus, and milestone audio cues (`25%`, `50%`, `75%`, `100%`).
* `[Controls]`: Remap any action using standard GTA V Control IDs.
* `[HUD_VR]`: Toggle on-demand HUD, display duration, and Green/Orange/Red percentage thresholds.

---

## 💻 Building from Source

If you want to compile `FuelVR.cs` yourself:
1. Reference `ScriptHookVDotNet3.dll` (and `System.Windows.Forms.dll` if needed by your compiler setup).
2. Compile as a **Class Library (`.dll`)** targeting **.NET Framework 4.8**.
3. Place the resulting `FuelVR.dll` alongside `FuelVR.ini` in your `GTA V/scripts/` folder.

---

## 📄 License

This project is open-source. Feel free to use, modify, or include it in your VR modpacks with credit.
