using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace FuelVR
{
    public class FuelVR : Script
    {
        // [General]
        private bool scriptEnabled = true;
        private bool showGasStationBlips = true;
        private string language = "ES";

        // [Consumption] - Calibrado realista (~1.2% cada 250m a fondo; 0 gasto parado)
        private float speedDivisor = 45000.0f;
        private float consumptionMultiplier = 1.0f;
        private float highRpmMultiplier = 1.20f;
        private float leakDrainPerSecond = 0.85f;
        private float randomSpawnFuelMin = 25.0f;
        private float randomSpawnFuelMax = 85.0f;

        // [Refuel]
        private float maxPumpVehicleDistance = 6.0f;
        private float maxPumpFootDistance = 2.2f;
        private float maxVehicleFootDistance = 2.5f;
        private float refuelRatePerSecond = 9.0f;
        private float fuelCostPerPercent = 1.5f;
        private float jerryCanFullTankBonus = 40.0f;
        private bool enableRefuelSounds = true;

        // [Controls]
        private Control inVehicleRefuelControl = Control.VehicleHorn;   // 86 (L3)
        private Control onFootRefuelControl = Control.Jump;              // 22 (A / Cross)
        private Control checkFuelHoldControl1 = Control.VehicleHorn;    // 86 (L3)
        private Control checkFuelHoldControl2 = Control.VehicleDuck;    // 73 (A / Cross)

        // [HUD_VR] - Consulta bajo demanda en vehiculos/motos
        private bool showHudCounter = true;
        private float hudDisplaySeconds = 3.0f;
        private float greenThresholdPercent = 51.0f;
        private float orangeThresholdPercent = 21.0f;

        // Estado en memoria por sesion
        private Dictionary<int, float> vehicleFuelMap = new Dictionary<int, float>();
        private Dictionary<int, float> vehicleMaxTankMap = new Dictionary<int, float>();
        private List<Blip> stationBlips = new List<Blip>();
        private Vehicle lastDrivenVehicle = null;
        private float accumulatedCost = 0.0f;
        private int lastSoundMilestone = -1;
        private float hudVisibleTimer = 0.0f;

        private readonly int[] pumpHashes = new int[]
        {
            -2007231801, 1339433404, 1694452750, 1933174915,
            -462817101, -469694731, -164877493
        };

        private readonly HashSet<int> electricVehicleHashes = new HashSet<int>()
        {
            (int)StringHash.AtStringHash("voltic"), (int)StringHash.AtStringHash("voltic2"),
            (int)StringHash.AtStringHash("raiden"), (int)StringHash.AtStringHash("cyclone"),
            (int)StringHash.AtStringHash("cyclone2"), (int)StringHash.AtStringHash("tezeract"),
            (int)StringHash.AtStringHash("neon"), (int)StringHash.AtStringHash("imorgon"),
            (int)StringHash.AtStringHash("iwagen"), (int)StringHash.AtStringHash("omnisegt"),
            (int)StringHash.AtStringHash("virtue"), (int)StringHash.AtStringHash("powersurge"),
            (int)StringHash.AtStringHash("dilettante"), (int)StringHash.AtStringHash("dilettante2"),
            (int)StringHash.AtStringHash("khamelion"), (int)StringHash.AtStringHash("surge"),
            (int)StringHash.AtStringHash("airtug"), (int)StringHash.AtStringHash("caddy"),
            (int)StringHash.AtStringHash("caddy2"), (int)StringHash.AtStringHash("caddy3")
        };

        private readonly Vector3[] gasStationCoords = new Vector3[]
        {
            new Vector3(49.418f, 2778.793f, 58.043f), new Vector3(263.894f, 2606.463f, 44.983f),
            new Vector3(1039.958f, 2671.134f, 39.550f), new Vector3(1207.260f, 2660.175f, 37.899f),
            new Vector3(2539.685f, 2594.192f, 37.944f), new Vector3(2679.858f, 3263.946f, 55.240f),
            new Vector3(2005.055f, 3773.887f, 32.403f), new Vector3(1687.156f, 4929.392f, 42.078f),
            new Vector3(1701.314f, 6416.028f, 32.763f), new Vector3(179.857f, 6602.839f, 31.868f),
            new Vector3(-94.461f, 6419.594f, 31.489f), new Vector3(-2554.996f, 2334.40f, 33.078f),
            new Vector3(-1800.375f, 803.661f, 138.651f), new Vector3(-1437.622f, -276.747f, 46.207f),
            new Vector3(-2096.243f, -320.286f, 13.168f), new Vector3(-724.619f, -935.1631f, 19.213f),
            new Vector3(-526.019f, -1211.003f, 18.184f), new Vector3(-70.2148f, -1761.792f, 29.534f),
            new Vector3(265.648f, -1261.309f, 29.292f), new Vector3(819.653f, -1028.846f, 26.403f),
            new Vector3(1208.951f, -1402.567f, 35.224f), new Vector3(1181.381f, -330.847f, 69.316f),
            new Vector3(620.843f, 269.100f, 103.089f), new Vector3(2581.321f, 362.039f, 108.468f),
            new Vector3(176.631f, -1562.025f, 29.263f), new Vector3(-319.292f, -1471.715f, 30.549f),
            new Vector3(1784.324f, 3330.55f, 41.253f)
        };

        public FuelVR()
        {
            LoadConfiguration();
            if (!scriptEnabled) return;

            if (showGasStationBlips) CreateGasStationBlips();

            Tick += OnTick;
            Aborted += OnAborted;
        }

        private void LoadConfiguration()
        {
            string iniPath = Path.Combine("scripts", "FuelVR.ini");
            ScriptSettings config = ScriptSettings.Load(iniPath);

            scriptEnabled = config.GetValue<bool>("General", "Enabled", true);
            showGasStationBlips = config.GetValue<bool>("General", "ShowGasStationBlips", true);
            language = config.GetValue<string>("General", "Language", "ES").ToUpper();

            speedDivisor = config.GetValue<float>("Consumption", "SpeedDivisor", 45000.0f);
            consumptionMultiplier = config.GetValue<float>("Consumption", "ConsumptionMultiplier", 1.0f);
            highRpmMultiplier = config.GetValue<float>("Consumption", "HighRpmMultiplier", 1.20f);
            leakDrainPerSecond = config.GetValue<float>("Consumption", "LeakDrainPerSecond", 0.85f);
            randomSpawnFuelMin = config.GetValue<float>("Consumption", "RandomSpawnFuelMin", 25.0f);
            randomSpawnFuelMax = config.GetValue<float>("Consumption", "RandomSpawnFuelMax", 85.0f);

            maxPumpVehicleDistance = config.GetValue<float>("Refuel", "MaxPumpVehicleDistance", 6.0f);
            maxPumpFootDistance = config.GetValue<float>("Refuel", "MaxPumpFootDistance", 2.2f);
            maxVehicleFootDistance = config.GetValue<float>("Refuel", "MaxVehicleFootDistance", 2.5f);
            refuelRatePerSecond = config.GetValue<float>("Refuel", "RefuelRatePerSecond", 9.0f);
            fuelCostPerPercent = config.GetValue<float>("Refuel", "FuelCostPerPercent", 1.5f);
            jerryCanFullTankBonus = config.GetValue<float>("Refuel", "JerryCanFullTankBonus", 40.0f);
            enableRefuelSounds = config.GetValue<bool>("Refuel", "EnableRefuelSounds", true);

            inVehicleRefuelControl = (Control)config.GetValue<int>("Controls", "InVehicleRefuelControl", 86);
            onFootRefuelControl = (Control)config.GetValue<int>("Controls", "OnFootRefuelControl", 22);

            checkFuelHoldControl1 = (Control)config.GetValue<int>("Controls", "CheckFuelHoldControl1", 86);
            checkFuelHoldControl2 = (Control)config.GetValue<int>("Controls", "CheckFuelHoldControl2", 73);
			
            showHudCounter = config.GetValue<bool>("HUD_VR", "ShowHudCounter", true);
			hudDisplaySeconds = config.GetValue<float>("HUD_VR", "HudDisplaySeconds", 3.0f);
            greenThresholdPercent = config.GetValue<float>("HUD_VR", "GreenThresholdPercent", 51.0f);
            orangeThresholdPercent = config.GetValue<float>("HUD_VR", "OrangeThresholdPercent", 21.0f);
        }

        private void CreateGasStationBlips()
        {
            for (int i = 0; i < gasStationCoords.Length; i++)
            {
                Blip blip = Blip.Create(gasStationCoords[i]);
                if (blip != null && blip.Exists())
                {
                    blip.Sprite = BlipSprite.JerryCan;
                    blip.Color = BlipColor.White;
                    blip.Scale = 0.75f;
                    blip.IsShortRange = true;
                    blip.Name = (language == "ES") ? "Gasolinera" : "Gas Station";
                    stationBlips.Add(blip);
                }
            }
        }
        private string GetText(string es, string en)
        {
            return (language == "ES") ? es : en;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_SCREEN_FADING_IN) || Function.Call<bool>(Hash.IS_SCREEN_FADING_OUT)) return;
			float deltaTime = Game.LastFrameTime;
            if (deltaTime <= 0.0f || deltaTime > 1.0f) deltaTime = 0.016f;

            Ped player = Game.Player.Character;
            if (player == null || !player.Exists()) return;

            CleanInvalidVehicles();

            if (player.IsInVehicle())
            {
                Vehicle currentVeh = player.CurrentVehicle;
                if (currentVeh != null && currentVeh.Exists())
                {
                    lastDrivenVehicle = currentVeh;

                    if (IsFuelApplicable(currentVeh))
                    {
                        EnsureVehicleRegistered(currentVeh);
                        ProcessFuelConsumption(currentVeh, deltaTime);
                        SyncPhysicalDashboardNeedle(currentVeh, vehicleFuelMap[currentVeh.Handle]);

                        if (showHudCounter)
                        {
                            bool check1 = IsControlHeldAnyGroup(checkFuelHoldControl1);
                            bool check2 = IsControlHeldAnyGroup(checkFuelHoldControl2);

                            if (check1 && check2)
                            {
                                hudVisibleTimer = hudDisplaySeconds;
                            }

                            if (hudVisibleTimer > 0.0f)
                            {
                                hudVisibleTimer -= deltaTime;
                                DrawFuelSubtitleHud(vehicleFuelMap[currentVeh.Handle]);
                            }
                        }

                        if (currentVeh.Driver == player)
                        {
                            HandleInVehicleRefuel(currentVeh, deltaTime);
                        }
                    }
                }
            }
            else
            {
                HandleOnFootRefuel(player, deltaTime);
            }
        }

        private bool IsFuelApplicable(Vehicle veh)
        {
            if (veh.ClassType == VehicleClass.Cycles) return false;
            if (electricVehicleHashes.Contains(veh.Model.Hash)) return false;
            if (veh.Model.IsBicycle || veh.Model.IsTrain) return false;
            return true;
        }

        private void EnsureVehicleRegistered(Vehicle veh)
        {
            if (!vehicleFuelMap.ContainsKey(veh.Handle))
            {
                Random rnd = new Random(veh.Handle + Environment.TickCount);
                int min = (int)Math.Round(randomSpawnFuelMin);
                int max = (int)Math.Round(randomSpawnFuelMax) + 1;
                // Blindaje: ningun vehiculo aparecera nunca con menos de un 5% de combustible
                if (min < 5) min = 5;
                if (max > 101) max = 101;
                if (max <= min) max = min + 1;

                float initialFuel = (float)rnd.Next(min, max);
                vehicleFuelMap.Add(veh.Handle, initialFuel);
            }

            if (!vehicleMaxTankMap.ContainsKey(veh.Handle))
            {
                float maxVolume = Function.Call<float>(
                    (Hash)0x642FC12F, // GET_VEHICLE_HANDLING_FLOAT
                    veh.Handle,
                    "CHandlingData",
                    "fPetrolTankVolume"
                );
                if (maxVolume < 20.0f || maxVolume > 150.0f) maxVolume = 65.0f;
                vehicleMaxTankMap.Add(veh.Handle, maxVolume);
            }
        }

        private void SyncPhysicalDashboardNeedle(Vehicle veh, float fuelPercentage)
        {
            float maxVolume = 65.0f;
            if (vehicleMaxTankMap.ContainsKey(veh.Handle))
            {
                maxVolume = vehicleMaxTankMap[veh.Handle];
            }

            float realLiters = (fuelPercentage / 100.0f) * maxVolume;
            veh.FuelLevel = realLiters;
        }

        private void ProcessFuelConsumption(Vehicle veh, float deltaTime)
        {
            float currentFuel = vehicleFuelMap[veh.Handle];

            // Fuga real solo si el deposito ha recibido disparos directos (PetrolTankHealth < 650)
            float tankHealth = Function.Call<float>(Hash.GET_VEHICLE_PETROL_TANK_HEALTH, veh.Handle);
            if (tankHealth < 650.0f && currentFuel > 0.0f)
            {
                currentFuel -= leakDrainPerSecond * deltaTime;
            }

            // Consumo estrictamente 0 en parado: solo consume si el motor esta encendido y Speed > 2.0f
            if (veh.IsEngineRunning && veh.Speed > 2.0f && currentFuel > 0.0f)
            {
                float frameScale = deltaTime * 60.0f;
                float safeDivisor = Math.Max(100.0f, speedDivisor);
                float burn = (veh.Speed * consumptionMultiplier / safeDivisor) * frameScale;

                if (veh.CurrentRPM > 0.85f)
                {
                    burn *= highRpmMultiplier;
                }

                currentFuel -= burn;
            }

            if (currentFuel <= 0.0f)
            {
                currentFuel = 0.0f;
                if (veh.IsEngineRunning) veh.IsEngineRunning = false;
                Function.Call(Hash.SET_VEHICLE_ENGINE_ON, veh.Handle, false, true, true);
            }

            vehicleFuelMap[veh.Handle] = currentFuel;
        }

        private void DrawFuelSubtitleHud(float fuelPercentage)
        {
            float clamped = fuelPercentage;
            if (clamped < 0.0f) clamped = 0.0f;
            if (clamped > 100.0f) clamped = 100.0f;

            int pct = (int)Math.Round(clamped);
            string colorTag = "~g~";

            if (pct < (int)orangeThresholdPercent)
            {
                colorTag = "~r~";
            }
            else if (pct < (int)greenThresholdPercent)
            {
                colorTag = "~o~";
            }

            string text = string.Format("FUEL: {0}{1}%~s~", colorTag, pct);
            Screen.ShowSubtitle(text, 100);
        }
        private int GetClosestPumpHandle(Vector3 position, float maxRadius)
        {
            for (int i = 0; i < pumpHashes.Length; i++)
            {
                int objHandle = Function.Call<int>(
                    Hash.GET_CLOSEST_OBJECT_OF_TYPE,
                    position.X,
                    position.Y,
                    position.Z,
                    maxRadius,
                    pumpHashes[i],
                    false,
                    false,
                    false
                );

                if (objHandle != 0 && Function.Call<bool>(Hash.DOES_ENTITY_EXIST, objHandle))
                {
                    return objHandle;
                }
            }
            return 0;
        }

        private Vehicle GetClosestVehicleSafe(Vector3 position, float maxRadius)
        {
            if (lastDrivenVehicle != null && lastDrivenVehicle.Exists())
            {
                if (lastDrivenVehicle.Position.DistanceTo(position) <= maxRadius)
                {
                    return lastDrivenVehicle;
                }
            }

            int vehHandle = Function.Call<int>(
                Hash.GET_CLOSEST_VEHICLE,
                position.X,
                position.Y,
                position.Z,
                maxRadius,
                0,
                71
            );

            if (vehHandle != 0 && Function.Call<bool>(Hash.DOES_ENTITY_EXIST, vehHandle))
            {
                Vehicle veh = Entity.FromHandle(vehHandle) as Vehicle;
                if (veh != null && veh.Exists())
                {
                    return veh;
                }
            }

            return null;
        }

        private bool IsControlHeldAnyGroup(Control ctrl)
        {
            int c = (int)ctrl;
            bool p0 = Function.Call<bool>(Hash.IS_CONTROL_PRESSED, 0, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, c);
            bool p2 = Function.Call<bool>(Hash.IS_CONTROL_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 2, c);
            return p0 || p2;
        }

        private void CheckMilestoneSound(float previousFuel, float newFuel)
        {
            if (!enableRefuelSounds) return;

            int[] milestones = new int[] { 25, 50, 75, 100 };
            for (int i = 0; i < milestones.Length; i++)
            {
                int m = milestones[i];
                if (previousFuel < (float)m && newFuel >= (float)m && lastSoundMilestone != m)
                {
                    lastSoundMilestone = m;
                    if (m == 100)
                    {
                        Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "CONFIRM_BEEP", "HUD_MINI_GAME_SOUNDSET", true);
                    }
                    else
                    {
                        Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "NAV_UP_DOWN", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
                    }
                    break;
                }
            }
        }

        private void ChargeAccumulatedFuelCost()
        {
            int totalToCharge = (int)Math.Round(accumulatedCost);
            if (totalToCharge > 0)
            {
                int actualCharge = Math.Min(totalToCharge, Game.Player.Money);
                if (actualCharge > 0)
                {
                    Game.Player.Money -= actualCharge;
                }
            }
            accumulatedCost = 0.0f;
        }

        private void HandleInVehicleRefuel(Vehicle veh, float deltaTime)
        {
            int pumpHandle = GetClosestPumpHandle(veh.Position, maxPumpVehicleDistance);
            if (pumpHandle == 0)
            {
                ChargeAccumulatedFuelCost();
                lastSoundMilestone = -1;
                return;
            }

            float currentFuel = vehicleFuelMap[veh.Handle];
            bool isHolding = IsControlHeldAnyGroup(inVehicleRefuelControl);

            if (currentFuel < 99.9f)
            {
                Screen.ShowHelpTextThisFrame(string.Format(GetText(
                    "Manten L3 para repostar combustible ({0}%).",
                    "Hold L3 to refuel ({0}%)."
                ), (int)Math.Round(currentFuel)));

                if (isHolding)
                {
                    // Mantener motor apagado sin bucle de arranque mientras se pulsa L3
                    Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, (int)inVehicleRefuelControl, true);
                    Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, (int)Control.VehicleAccelerate, true);

                    if (veh.IsEngineRunning)
                    {
                        veh.IsEngineRunning = false;
                    }
                    Function.Call(Hash.SET_VEHICLE_ENGINE_ON, veh.Handle, false, true, true);

                    float prevFuel = currentFuel;
                    float fuelToAdd = refuelRatePerSecond * deltaTime;
                    if (currentFuel + fuelToAdd >= 100.0f)
                    {
                        fuelToAdd = 100.0f - currentFuel;
                    }

                    float nextCost = accumulatedCost + (fuelToAdd * fuelCostPerPercent);
                    if (Game.Player.Money < (int)Math.Ceiling(nextCost))
                    {
                        ChargeAccumulatedFuelCost();
                        Screen.ShowHelpTextThisFrame(GetText(
                            "No tienes suficiente dinero para seguir repostando.",
                            "Not enough money to continue refueling."
                        ));
                        return;
                    }

                    accumulatedCost = nextCost;
                    currentFuel += fuelToAdd;
                    vehicleFuelMap[veh.Handle] = currentFuel;
                    SyncPhysicalDashboardNeedle(veh, currentFuel);
                    CheckMilestoneSound(prevFuel, currentFuel);

                    if (currentFuel >= 99.9f)
                    {
                        ChargeAccumulatedFuelCost();
                    }
                }
                else
                {
                    ChargeAccumulatedFuelCost();
                    lastSoundMilestone = -1;
                }
            }
            else
            {
                ChargeAccumulatedFuelCost();
                lastSoundMilestone = -1;
                Screen.ShowHelpTextThisFrame(GetText(
                    "Tanque lleno (100%).",
                    "Tank full (100%)."
                ));
            }
        }
        private void HandleOnFootRefuel(Ped player, float deltaTime)
        {
            Vehicle targetVeh = GetClosestVehicleSafe(player.Position, maxVehicleFootDistance);
            if (targetVeh == null || !targetVeh.Exists() || !IsFuelApplicable(targetVeh))
            {
                ChargeAccumulatedFuelCost();
                lastSoundMilestone = -1;
                return;
            }

            int pumpHandle = GetClosestPumpHandle(player.Position, maxPumpFootDistance);
            bool hasPetrolCanEquipped = (player.Weapons.Current != null && player.Weapons.Current.Hash == WeaponHash.PetrolCan);

            if (pumpHandle == 0 && !hasPetrolCanEquipped)
            {
                ChargeAccumulatedFuelCost();
                lastSoundMilestone = -1;
                return;
            }

            EnsureVehicleRegistered(targetVeh);
            float currentFuel = vehicleFuelMap[targetVeh.Handle];

            // Solo boton A (universal: Jump 22 / FrontendAccept 201 / Context 51)
            bool isHoldingA = IsControlHeldAnyGroup(onFootRefuelControl)
                           || IsControlHeldAnyGroup(Control.FrontendAccept)
                           || IsControlHeldAnyGroup(Control.Context);

            // CASO A: Repostaje a pie junto al surtidor
            if (pumpHandle != 0)
            {
                if (currentFuel < 99.9f)
                {
                    Screen.ShowHelpTextThisFrame(string.Format(GetText(
                        "Manten pulsado A para repostar ({0}%).",
                        "Hold A to refuel ({0}%)."
                    ), (int)Math.Round(currentFuel)));

                    if (isHoldingA)
                    {
                        Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, (int)Control.Jump, true);
                        targetVeh.IsEngineRunning = false;

                        float prevFuel = currentFuel;
                        float fuelToAdd = refuelRatePerSecond * deltaTime;
                        if (currentFuel + fuelToAdd >= 100.0f)
                        {
                            fuelToAdd = 100.0f - currentFuel;
                        }

                        float nextCost = accumulatedCost + (fuelToAdd * fuelCostPerPercent);
                        if (Game.Player.Money < (int)Math.Ceiling(nextCost))
                        {
                            ChargeAccumulatedFuelCost();
                            Screen.ShowHelpTextThisFrame(GetText(
                                "No tienes suficiente dinero para seguir repostando.",
                                "Not enough money to continue refueling."
                            ));
                            return;
                        }

                        accumulatedCost = nextCost;
                        currentFuel += fuelToAdd;
                        vehicleFuelMap[targetVeh.Handle] = currentFuel;
                        SyncPhysicalDashboardNeedle(targetVeh, currentFuel);
                        CheckMilestoneSound(prevFuel, currentFuel);

                        if (currentFuel >= 99.9f)
                        {
                            ChargeAccumulatedFuelCost();
                        }
                    }
                    else
                    {
                        ChargeAccumulatedFuelCost();
                        lastSoundMilestone = -1;
                    }
                }
                else
                {
                    ChargeAccumulatedFuelCost();
                    lastSoundMilestone = -1;
                    Screen.ShowHelpTextThisFrame(GetText(
                        "Tanque lleno (100%).",
                        "Tank full (100%)."
                    ));
                }
            }
            // CASO B: Repostaje de emergencia con bidon (PetrolCan) en la mano
            else if (hasPetrolCanEquipped && currentFuel < 99.9f)
            {
                ChargeAccumulatedFuelCost();
                Weapon currentWeapon = player.Weapons.Current;
                int currentAmmo = currentWeapon.Ammo;
                int maxAmmo = currentWeapon.MaxAmmo;
                if (maxAmmo <= 0) maxAmmo = 4500;

                if (currentAmmo <= 0)
                {
                    Screen.ShowHelpTextThisFrame(GetText(
                        "El bidon de gasolina esta vacio.",
                        "The jerry can is empty."
                    ));
                    lastSoundMilestone = -1;
                    return;
                }

                int canPercent = (int)Math.Round(((float)currentAmmo / (float)maxAmmo) * 100.0f);
                Screen.ShowHelpTextThisFrame(string.Format(GetText(
                    "Manten pulsado A para repostar con bidon (Tanque: {0}% | Bidon: {1}%).",
                    "Hold A to refuel with jerry can (Tank: {0}% | Can: {1}%)."
                ), (int)Math.Round(currentFuel), canPercent));

                if (isHoldingA)
                {
                    Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, (int)Control.Jump, true);
                    targetVeh.IsEngineRunning = false;

                    float prevFuel = currentFuel;
                    float fuelToAdd = refuelRatePerSecond * deltaTime;
                    if (currentFuel + fuelToAdd >= 100.0f)
                    {
                        fuelToAdd = 100.0f - currentFuel;
                    }

                    float ammoPerFuelPercent = (float)maxAmmo / Math.Max(1.0f, jerryCanFullTankBonus);
                    int ammoNeeded = (int)Math.Ceiling(fuelToAdd * ammoPerFuelPercent);

                    if (ammoNeeded > currentAmmo)
                    {
                        fuelToAdd = (float)currentAmmo / ammoPerFuelPercent;
                        ammoNeeded = currentAmmo;
                    }

                    currentWeapon.Ammo = Math.Max(0, currentAmmo - ammoNeeded);
                    currentFuel += fuelToAdd;
                    if (currentFuel > 100.0f) currentFuel = 100.0f;

                    vehicleFuelMap[targetVeh.Handle] = currentFuel;
                    SyncPhysicalDashboardNeedle(targetVeh, currentFuel);
                    CheckMilestoneSound(prevFuel, currentFuel);
                }
                else
                {
                    lastSoundMilestone = -1;
                }
            }
        }

        private void CleanInvalidVehicles()
        {
            if (vehicleFuelMap.Count == 0) return;

            List<int> toRemove = null;
            foreach (KeyValuePair<int, float> kvp in vehicleFuelMap)
            {
                if (!Function.Call<bool>(Hash.DOES_ENTITY_EXIST, kvp.Key))
                {
                    if (toRemove == null) toRemove = new List<int>();
                    toRemove.Add(kvp.Key);
                }
            }

            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    vehicleFuelMap.Remove(toRemove[i]);
                    vehicleMaxTankMap.Remove(toRemove[i]);
                }
            }
        }

        private void OnAborted(object sender, EventArgs e)
        {
            ChargeAccumulatedFuelCost();
            for (int i = 0; i < stationBlips.Count; i++)
            {
                if (stationBlips[i] != null && stationBlips[i].Exists())
                {
                    stationBlips[i].Delete();
                }
            }
            stationBlips.Clear();
        }
    }
}
