
using UnityEngine;

public class PhoneUIManager : MonoBehaviour
{
    [Header("Phone Pages")]
    public GameObject[] pages;

    [Header("Debug")]
    [SerializeField] private int currentPage;

    private void Start()
    {
        OpenPage(0);
    }

    public void OpenPage(int index)
    {
        if (pages == null ||
            index < 0 ||
            index >= pages.Length)
        {
            Debug.LogWarning("Invalid phone page.");
            return;
        }

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null)
            {
                pages[i].SetActive(i == index);
            }
        }

        currentPage = index;

        Debug.Log("PEEK Phone Page: " + index);
    }
}
