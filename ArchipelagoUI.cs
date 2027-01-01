using FakutoriArchipelago.Archipelago;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FakutoriArchipelago;

public class ArchipelagoUI : MonoBehaviour
{
    private TMP_InputField hostField;
    private TMP_InputField playerField;
    private TMP_InputField passwordField;
    private Button connectButton;
    private TMP_Text connectButtonLabel;
    private TMP_Text statusText;
    private bool built;

    private float connectingUntil;
    private string shownState;

    private System.Action enableControls;
    private System.Action disableControls;

    public void Build(TMP_InputField inputTemplate, Button buttonTemplate, TMP_Text labelTemplate, object menuControls)
    {
        if (built)
        {
            return;
        }
        built = true;

        if (menuControls != null)
        {
            var enable = menuControls.GetType().GetMethod("Enable", System.Type.EmptyTypes);
            var disable = menuControls.GetType().GetMethod("Disable", System.Type.EmptyTypes);
            if (enable != null)
            {
                enableControls = () => enable.Invoke(menuControls, null);
            }
            if (disable != null)
            {
                disableControls = () => disable.Invoke(menuControls, null);
            }
        }

        var layoutGroup = GetComponent<VerticalLayoutGroup>() ?? gameObject.AddComponent<VerticalLayoutGroup>();
        layoutGroup.padding = new RectOffset(24, 24, 24, 24);
        layoutGroup.spacing = 12f;
        layoutGroup.childAlignment = TextAnchor.UpperLeft;
        layoutGroup.childControlWidth = true;
        layoutGroup.childControlHeight = false;
        layoutGroup.childForceExpandWidth = true;
        layoutGroup.childForceExpandHeight = false;

        statusText = CloneLabel(labelTemplate, "", 24f, 30f);

        hostField = CloneField(inputTemplate, "Host (e.g. archipelago.gg:38281)");
        playerField = CloneField(inputTemplate, "Slot name");
        passwordField = CloneField(inputTemplate, "Password (optional)");
        passwordField.contentType = TMP_InputField.ContentType.Password;
        passwordField.ForceLabelUpdate();

        connectButton = CloneButton(buttonTemplate, "Connect");
        connectButtonLabel = connectButton.GetComponentInChildren<TMP_Text>(true);
        connectButton.onClick.AddListener(OnConnectClicked);

        hostField.text = ArchipelagoClient.ServerData.Uri ?? "";
        playerField.text = ArchipelagoClient.ServerData.SlotName ?? "";
        passwordField.text = ArchipelagoClient.ServerData.Password ?? "";

        RefreshStatus();
    }

    void OnEnable()
    {
        shownState = null;
        if (built)
        {
            RefreshStatus();
        }
    }

    void Update()
    {
        if (built)
        {
            RefreshStatus();
        }
    }

    void RefreshStatus()
    {
        if (statusText == null)
        {
            return;
        }

        bool connected = ArchipelagoClient.Authenticated;
        bool connecting = !connected && Time.realtimeSinceStartup < connectingUntil;

        string state;
        if (connected)
        {
            state = "Connected";
        }
        else if (connecting)
        {
            state = "Connecting…";
        }
        else
        {
            state = "Disconnected";
        }

        if (state == shownState)
        {
            return;
        }
        shownState = state;

        if (connected)
        {
            connectingUntil = 0f;
            Plugin.SaveLastConnection();
        }

        statusText.text = Plugin.APDisplayInfo + " — " + state;

        bool editable = !connected && !connecting;
        hostField.interactable = editable;
        playerField.interactable = editable;
        passwordField.interactable = editable;

        if (connectButtonLabel != null)
        {
            connectButtonLabel.text = connected ? "Disconnect" : "Connect";
        }
        connectButton.interactable = !connecting;
    }

    TMP_Text CloneLabel(TMP_Text template, string content, float fontSize, float height)
    {
        var clone = Instantiate(template.gameObject, transform, false);
        clone.name = "AP_Label";
        clone.SetActive(true);
        var text = clone.GetComponent<TMP_Text>();
        text.text = content;
        text.fontSize = fontSize;
        Normalize(clone, height);
        return text;
    }

    TMP_InputField CloneField(TMP_InputField template, string placeholder)
    {
        var clone = Instantiate(template.gameObject, transform, false);
        clone.name = "AP_Field";
        clone.SetActive(true);
        var input = clone.GetComponent<TMP_InputField>();
        input.onValueChanged = new TMP_InputField.OnChangeEvent();
        input.onEndEdit = new TMP_InputField.SubmitEvent();
        input.onSubmit = new TMP_InputField.SubmitEvent();
        input.contentType = TMP_InputField.ContentType.Standard;
        input.text = "";
        if (input.placeholder is TMP_Text placeholderText)
        {
            placeholderText.text = placeholder;
        }

        input.onSelect.AddListener(_ => disableControls?.Invoke());
        input.onDeselect.AddListener(_ => enableControls?.Invoke());

        Normalize(clone, 48f);
        return input;
    }

    Button CloneButton(Button template, string label)
    {
        var clone = Instantiate(template.gameObject, transform, false);
        clone.name = "AP_ConnectButton";
        clone.SetActive(true);
        var button = clone.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        var text = clone.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.text = label;
        }
        Normalize(clone, 56f);
        return button;
    }

    static void Normalize(GameObject go, float preferredHeight)
    {
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        var layoutElement = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        layoutElement.minHeight = preferredHeight;
        layoutElement.preferredHeight = preferredHeight;
    }

    void OnConnectClicked()
    {
        if (ArchipelagoClient.Authenticated)
        {
            Plugin.ArchipelagoClient.Disconnect();
            return;
        }

        ArchipelagoClient.ServerData.Uri = hostField.text;
        ArchipelagoClient.ServerData.SlotName = playerField.text;
        ArchipelagoClient.ServerData.Password = passwordField.text;

        if (!string.IsNullOrWhiteSpace(playerField.text))
        {
            connectingUntil = Time.realtimeSinceStartup + 10f;
            Plugin.ArchipelagoClient.Connect();
        }
    }
}
