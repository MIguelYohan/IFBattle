using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private GameObject painelConfiguracoes;
    [SerializeField] private GameObject painelBotoes;

    public void Jogar()
    {
        SceneManager.LoadScene("Fight"); // troque pelo nome exato da sua cena de luta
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
        AudioListener.volume = valor;
    }

    public void Sair()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}