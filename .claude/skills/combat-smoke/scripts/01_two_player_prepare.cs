// execute_code action:"execute" (Play Mode 진입 전, 메인 에디터). MPPM 태그 보장 + Player 2 활성화.
// 내부 API(UnityEditor.MultiplayerModule, Unity 6000.3 / MPPM 2.0.2)를 리플렉션으로 쓴다. 버전이 바뀌면 타입 이름을 다시 확인한다.
var Sb = new System.Text.StringBuilder();
System.Reflection.Assembly Asm = null;
foreach (var A in System.AppDomain.CurrentDomain.GetAssemblies()) if (A.GetName().Name == "UnityEditor.MultiplayerModule") Asm = A;
var Flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var Mppm = Asm.GetType("Unity.Multiplayer.PlayMode.Editor.MultiplayerPlaymode");
var TagsObj = Mppm.GetProperty("PlayerTags", Flags).GetValue(null, null);
var AddTag = TagsObj.GetType().GetMethod("Add", Flags);
var Contains = TagsObj.GetType().GetMethod("Contains", Flags);
foreach (string T in new[] { "AutoHost", "AutoJoin" }) {
  if (!(bool)Contains.Invoke(TagsObj, new object[] { T })) { var Args = new object[] { T, null }; Sb.AppendLine("register " + T + "=" + AddTag.Invoke(TagsObj, Args)); }
}
var P1 = Mppm.GetProperty("PlayerOne", Flags).GetValue(null, null);
var P2 = Mppm.GetProperty("PlayerTwo", Flags).GetValue(null, null);
var PlayerAddTag = P1.GetType().GetMethod("AddTag", Flags);
var TagsProp = P1.GetType().GetProperty("Tags", Flags);
if (System.Array.IndexOf((string[])TagsProp.GetValue(P1, null), "AutoHost") < 0) { var A1 = new object[] { "AutoHost", null }; Sb.AppendLine("P1 AutoHost=" + PlayerAddTag.Invoke(P1, A1)); }
if (System.Array.IndexOf((string[])TagsProp.GetValue(P2, null), "AutoJoin") < 0) { var A2 = new object[] { "AutoJoin", null }; Sb.AppendLine("P2 AutoJoin=" + PlayerAddTag.Invoke(P2, A2)); }
var StateProp = P2.GetType().GetProperty("PlayerState", Flags);
string State = StateProp.GetValue(P2, null).ToString();
if (State == "NotLaunched") {
  var Activate = P2.GetType().GetMethod("Activate", Flags);
  var Args2 = new object[] { null, null };
  Sb.AppendLine("activate P2=" + Activate.Invoke(P2, Args2) + " err=" + (Args2[0] != null ? Args2[0].ToString() : "none"));
}
Sb.AppendLine("P1 tags=" + string.Join(",", (string[])TagsProp.GetValue(P1, null)) + " P2 tags=" + string.Join(",", (string[])TagsProp.GetValue(P2, null)) + " P2 state=" + StateProp.GetValue(P2, null));
return Sb.ToString();
