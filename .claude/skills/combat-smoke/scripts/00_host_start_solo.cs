// execute_code action:"execute" (Play Mode 진입 후). 1인 디버그 게이트 허용 + Direct 호스트 시작.
var Gate = ProjectEXO.Networking.NetworkSessionGate.Instance;
var F = Gate.GetType().GetField("bAllowSoloForDebug", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
F.SetValue(Gate, true);
var Boot = UnityEngine.Object.FindFirstObjectByType<ProjectEXO.Networking.NetworkSpikeBootstrap>();
var Nm = Unity.Netcode.NetworkManager.Singleton;
// 메인 에디터에 AutoHost 태그가 있으면 호스트가 이미 떠 있다. 그 경우 solo 플래그가 늦게 켜진 것이므로 게이트를 재평가한다.
var Refresh = Gate.GetType().GetMethod("Refresh", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
if (Nm != null && Nm.IsListening) { Refresh.Invoke(Gate, null); return "already listening host=" + Nm.IsHost + " gateStarted=" + Gate.bIsStarted + " (Refresh 호출)"; }
var M = Boot.GetType().GetMethod("RunCreate", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
M.Invoke(Boot, null);
return "solo=" + F.GetValue(Gate) + " RunCreate invoked";
