using System.Collections;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using GHPC;
using GHPC.State;
using GHPC.Vehicle;

[assembly: MelonInfo(typeof(GunfireDefrost.DefrosterModClass), "Defroster Mod", "1.0.0", "Bluehawk")]
[assembly: MelonGame("Radian Simulations LLC", "GHPC")]

namespace GunfireDefrost
{
    public class Defroster : MonoBehaviour
    {
        public UnitInfoBroker broker;
        public Material[] materials;
        private float _min;
        private float _max;

        public void Awake()
        {
            broker = transform.root.GetComponent<Vehicle>().InfoBroker;
            broker.WeaponFired += this.Firing;
            _min = DefrosterModClass.minimum.Value;
            _max = DefrosterModClass.maximum.Value;
        }

        public void LateUpdate()
        {
            if (materials == null) return;

            float curVal = materials[0].GetFloat("_Global_SnowLevel");
            if (broker.IsVisiblyOnFire) {
                if (curVal <= 0f) { enabled = false; MelonLogger.Msg("Vehicle fully defrosted by fire, shutting down Defroster."); return; }
                foreach (Material net in materials) {
                    net.SetFloat("_Global_SnowLevel", curVal - (Time.deltaTime / 100f));
                }
                return;
            }

            float delta;            
            if (curVal > _max) delta = _max - curVal;
            else if (curVal < _min) delta = _min - curVal;
            else delta = (GHPC.World.Weather.Instance._snowiness >= 0.5f) ? (Time.deltaTime / 350f) : (Time.deltaTime / 500f);

            foreach (Material net in materials) {  
                net.SetFloat("_Global_SnowLevel", curVal + delta);
            }            
        }

        private void Firing(AmmoType ammoType, GHPC.Weapons.LiveRound liveRound)
        {            
            float delta;
            if (ammoType.ShortName == AmmoType.AmmoShortName.Missile || ammoType.Caliber >= 73f) delta = 0.2f;            
            else if (ammoType.Caliber < 73f && ammoType.Caliber > 14.5f)                         delta = 0.02f;
            else                                                                                 delta = 0.002f;

            foreach (Material vicMat in materials) {
                float curVal = vicMat.GetFloat("_Global_SnowLevel");
                vicMat.SetFloat("_Global_SnowLevel", (curVal - delta));
            }            
        }

    }
    public class DefrosterModClass : MelonMod
    {
        public static MelonPreferences_Entry<float> minimum;
        public static MelonPreferences_Entry<float> maximum;
        private static int count;        
        
        public override void OnInitializeMelon()
        {
            MelonPreferences_Category cfg = MelonPreferences.CreateCategory("Defroster");
            minimum = cfg.CreateEntry<float>("Minimum frost", 0.1f);
            minimum.Comment = "default: 0.1 - capped at 0";

            maximum = cfg.CreateEntry<float>("Maximum frost", 0.95f);
            maximum.Comment = "default: 0.95 - capped at 1";
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            if (sceneName == "MainMenu2_Scene" || sceneName == "MainMenu2-1_Scene"
                || sceneName == "t64_menu" || sceneName == "leo2_menu")
                return;

            count = 0;
            StateController.RunOrDefer(GameState.GameReady, new GameStateEventHandler(AddComponents), GameStatePriority.Medium);
        }

        public IEnumerator AddComponents(GameState _) 
        {
            if (count > 0) yield break;
            count++;
            if (!GHPC.World.Weather.Instance.IsWinter) yield break;
            

            if (minimum.Value > maximum.Value) {
                float temp = minimum.Value;
                minimum.Value = maximum.Value;
                maximum.Value = temp;
                MelonLogger.Msg($"Minimum and maximum values were inverted! Correcting now...");
            }
            if (minimum.Value < 0f) minimum.Value = 0f;
            if (maximum.Value > 1f) maximum.Value = 1f;
            MelonLogger.Msg($"Minimum set at: {minimum.Value} - maximum set at: {maximum.Value}.");

            Vehicle[] list = GameObject.FindObjectsByType<Vehicle>(FindObjectsSortMode.None);
            foreach (Vehicle vehicle in list) {
                if (vehicle.gameObject.GetComponent<Defroster>() != null) continue;
                Defroster defroster = vehicle.gameObject.AddComponent<Defroster>();                
                
                List<Material> materialsList = new List<Material>();
                Renderer[] renderers = vehicle.gameObject.GetComponentsInChildren<Renderer>();
                
                foreach (Renderer renderer in renderers) {
                    foreach (Material mat in renderer.materials) {
                        if (mat.shader.name == "GHPC/VehicleShader" || mat.shader.name == "CamoNet" || mat.shader.name == "ghpc_decal") materialsList.Add(mat);
                        mat.SetFloat("_Global_SnowLevel", maximum.Value);
                    }
                }
                
                defroster.materials = materialsList.ToArray();
            }
            yield break; 
        }
    }
}
