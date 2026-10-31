// execute_code action:"execute". Player 2 상태 확인 (Launched 가 돼야 Play 진입).
System.Reflection.Assembly Asm = null;
foreach (var A in System.AppDomain.CurrentDomain.GetAssemblies()) if (A.GetName().Name == "UnityEditor.MultiplayerModule") Asm = A;
var Flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var Mppm = Asm.GetType("Unity.Multiplayer.PlayMode.Editor.MultiplayerPlaymode");
var P2 = Mppm.GetProperty("PlayerTwo", Flags).GetValue(null, null);
return "P2 state=" + P2.GetType().GetProperty("PlayerState", Flags).GetValue(P2, null) + " playing=" + UnityEngine.Application.isPlaying;
