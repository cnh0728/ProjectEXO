using NUnit.Framework;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class LobbyUiDataTests
    {
        private const string LobbyDataPath = "Assets/Data/UI/DA_LobbyUi.asset";
        private const string StartFlowDataPath = "Assets/Data/UI/DA_StartFlowUi.asset";

        [Test]
        public void StartFlow_ReferencesLobbyData()
        {
            StartFlowUiData Flow = AssetDatabase.LoadAssetAtPath<StartFlowUiData>(StartFlowDataPath);
            Assert.IsNotNull(Flow, StartFlowDataPath);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<LobbyUiData>(LobbyDataPath), Flow.Lobby, "DA_StartFlowUi.Lobby");
        }

        [Test]
        public void LobbyData_SpritesAssigned()
        {
            LobbyUiData Data = Load();
            Assert.IsNotNull(Data.Background, nameof(Data.Background));
            Assert.IsNotNull(Data.Vignette, nameof(Data.Vignette));
            Assert.IsNotNull(Data.CodeCellSprite, nameof(Data.CodeCellSprite));
            Assert.IsNotNull(Data.EndingSeal, nameof(Data.EndingSeal));
            Assert.IsNotNull(Data.DisconnectSeal, nameof(Data.DisconnectSeal));
            Assert.IsNotNull(Data.SajuBackdrop, nameof(Data.SajuBackdrop));
        }

        [Test]
        public void LobbyData_CopyFilledAndFormatsValid()
        {
            LobbyUiData Data = Load();
            string[] Copy =
            {
                Data.Title, Data.CodeLabel, Data.JoinPlaceholder, Data.HostLabel, Data.JoinLabel, Data.StartLabel, Data.LeaveLabel,
                Data.CreatingStatus, Data.JoiningStatus, Data.ReadyStatus, Data.JoinedStatus, Data.EndingTitle, Data.EndingBody,
                Data.DisconnectTitle, Data.DisconnectBody, Data.ReturnLabel, Data.MainDisconnectedStatus,
                Data.NameLabel, Data.NamePlaceholder, Data.HostMark, Data.HostDesc, Data.JoinMark, Data.JoinDesc, Data.OrMark,
                Data.OwnSajuPendingStatus, Data.PartnerSajuPendingStatus, Data.SajuWriteLabel, Data.SajuRewriteLabel
            };
            foreach (string Line in Copy) Assert.IsFalse(string.IsNullOrWhiteSpace(Line), "빈 문구가 있다");

            StringAssert.Contains("1", string.Format(Data.WaitingFormat, 1, 2));
            StringAssert.Contains("2", string.Format(Data.WaitingFormat, 1, 2));
            StringAssert.Contains("오류", string.Format(Data.FailedFormat, "오류"));
            StringAssert.Contains("戊午", string.Format(Data.PartnerSajuFormat, "戊午"));
        }

        private static LobbyUiData Load()
        {
            LobbyUiData Data = AssetDatabase.LoadAssetAtPath<LobbyUiData>(LobbyDataPath);
            Assert.IsNotNull(Data, LobbyDataPath);
            return Data;
        }
    }
}
