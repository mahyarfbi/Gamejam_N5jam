using TMPro;
using UnityEngine;

using Photon.Pun;
using Photon.Realtime;

public class NetworkInfoUI : MonoBehaviour
{
    public TMP_Text infoText;
   
    void Update()
    {
        if (infoText == null) return;
     
        string region = PhotonNetwork.CloudRegion;
        if (string.IsNullOrEmpty(region)) region = "(auto)";

        string room = (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
            ? PhotonNetwork.CurrentRoom.Name
            : "(not in room)";

        infoText.text =
      $"AppId: {PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime}\n" +
      $"Region: {region}\n" +
      $"GameVersion: {PhotonNetwork.GameVersion}\n" +
      $"Room: {room}\n" +
      $"Connected: {PhotonNetwork.IsConnected}\n" +
      $"Players: {(PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom.PlayerCount : 0)}/" +
      $"{(PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom.MaxPlayers : 0)}";
    }
}