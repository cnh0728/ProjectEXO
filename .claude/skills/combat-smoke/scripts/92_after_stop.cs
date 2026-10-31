// execute_code action:"execute" (manage_editor stop 이후). 씬 더티 확인 + MPPM Player 2가 떠 있으면 비활성화.
var Sb = new System.Text.StringBuilder();
Sb.AppendLine("playing=" + UnityEngine.Application.isPlaying + " dirty=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty);
System.Reflection.Assembly Asm = null;
foreach (var A in System.AppDomain.CurrentDomain.GetAssemblies()) if (A.GetName().Name == "UnityEditor.MultiplayerModule") Asm = A;
if (Asm != null) {
  var Flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
  var Mppm = Asm.GetType("Unity.Multiplayer.PlayMode.Editor.MultiplayerPlaymode");
  var P2 = Mppm.GetProperty("PlayerTwo", Flags).GetValue(null, null);
  string State = P2.GetType().GetProperty("PlayerState", Flags).GetValue(P2, null).ToString();
  if (State != "NotLaunched") { var Args = new object[] { null }; Sb.AppendLine("deactivate P2=" + P2.GetType().GetMethod("Deactivate", Flags).Invoke(P2, Args)); }
  else Sb.AppendLine("P2 not launched");
}
return Sb.ToString();
