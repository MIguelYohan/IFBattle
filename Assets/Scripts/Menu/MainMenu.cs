using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private GameObject painelConfiguracoes;
    [SerializeField] private GameObject painelBotoes;
    [SerializeField] private AudioMixer audioMixer;

    public void Jogar()
    {
        SceneManager.LoadScene("Fight"); // nome exato da sua cena de luta
    }

    public void AbrirConfiguracoes()
    {
        painelBotoes.SetActive(false);
        painelConfiguracoes.SetActive(true);
    }

    public void FecharConfiguracoes()
    {
        painelConfiguracoes.SetActive(false);
        painelBotoes.SetActive(true);
    }

    public void MudarVolume(float valor)
    {
        // valor de 0.0001 a 1 no slider
        audioMixer.SetFloat("Volume", Mathf.Log10(valor) * 20);
    }

    public void Sair()
    {
        Debug.Log("Saindo do jogo...");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}