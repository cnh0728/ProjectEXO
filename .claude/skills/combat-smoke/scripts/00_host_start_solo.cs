// execute_code action:"execute" (Play Mode 진입 후). 1인 디버그 게이트 허용 + Direct 호스트 시작.
var Gate = ProjectEXO.Networking.NetworkSessionGate.Instance;
var F = Gate.GetType().GetField("bAllowSoloForDebug", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
F.SetValue(Gate, true);
var Boot = UnityEngine.Object.FindFirstObjectByType<ProjectEXO.Networking.NetworkSpikeBootstrap>();
var Nm = Unity.Netcode.NetworkManager.Singleton;
if (Nm != null && Nm.IsListening) { return "already listening host=" + Nm.IsHost; }
var M = Boot.GetType().GetMethod("RunCreate", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
M.Invoke(Boot, null);
return "solo=" + F.GetValue(Gate) + " RunCreate invoked";
