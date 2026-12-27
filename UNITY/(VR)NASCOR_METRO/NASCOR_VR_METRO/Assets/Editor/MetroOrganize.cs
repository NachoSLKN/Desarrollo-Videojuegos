using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class MetroOrganize
{
    [MenuItem("Tools/NASCOR/Organize")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var entries=new List<string>();
        void Move(string oldPath,string destination)
        {
            string from="Assets/"+oldPath;
            string to="Assets/"+destination;
            if(!File.Exists(from)&&!AssetDatabase.IsValidFolder(from))return;
            if(File.Exists(to)||Directory.Exists(to))throw new IOException("Destination exists: "+to);
            string parent="Assets";
            foreach(string part in destination.Substring(0,destination.LastIndexOf('/')).Split('/')){
                if(!AssetDatabase.IsValidFolder(parent+"/"+part))
                    AssetDatabase.CreateFolder(parent,part);
                parent+="/"+part;
            }
            string guid=AssetDatabase.AssetPathToGUID(from);
            string error=AssetDatabase.MoveAsset(from,to);
            if(!string.IsNullOrEmpty(error)||string.IsNullOrEmpty(guid)||guid!=AssetDatabase.AssetPathToGUID(to))
                throw new IOException(from+" "+error);
            entries.Add(guid+" "+from+" -> "+to);
        }
        AssetDatabase.DisallowAutoRefresh();
        try{
            Move("Tren/81-720-yauza.zip","Archives/Models/81-720-yauza.zip");
            Move("Estacion/free-subway-station-r46-subway.zip","Archives/Models/free-subway-station-r46-subway.zip");
            Move("Scripts/NASCOR_Outline_Unity63_Corregido.zip","Archives/Tools/NASCOR_Outline_Unity63_Corregido.zip");
            Move("Scripts/INSTALACION.txt","Archives/Tools/INSTALACION.txt");
            Move("Tren","Art/Train");
            Move("Estacion","Art/Station");
            Move("Personaje","Art/Characters/Passengers");
            Move("genSuit","Art/Characters/Passengers/genSuit");
            Move("Animations/Animated Hands","Art/Characters/Hands");
            Move("Animations","Art/Train/Animations");
            Move("VR TRAIN","Prefabs/XR");
            Move("Scripts/Assets/Scripts/Outline.cs","Scripts/Rendering/Outline.cs");
            Move("Scripts/Assets/NASCOR_Outline","Art/Rendering/Outline");
            Move("Scripts/Scripts_clase","Scripts/Legacy/Exercises");
            Move("Scripts/Scripts Movimiento","Scripts/Legacy/TrainMovement");
            foreach(string name in new[]{"interaccion.cs","InteraccionNew.cs","miprimerscript.cs"})
                Move("Scripts/"+name,"Scripts/Legacy/Exercises/"+name);
            Move("Scripts/VR/interaciones/Borrar","Scripts/Legacy/XR");
            Move("Scripts/VR/interaciones","Scripts/VR/Interactions");
            Move("InputSystem_Actions.inputactions","Settings/Input/InputSystem_Actions.inputactions");
        }finally{
            AssetDatabase.AllowAutoRefresh();
            File.AppendAllLines("NASCOR-moves.txt",entries);
            AssetDatabase.SaveAssets();
        }
        Debug.Log("NASCOR moved "+entries.Count+" assets or folders");
    }
}
