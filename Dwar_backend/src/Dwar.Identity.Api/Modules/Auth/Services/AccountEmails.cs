using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Email;

namespace Dwar.Identity.Api.Modules.Auth.Services;

/// <summary>
/// Account emails (welcome, account created by an admin, password reset, password changed) in English, Marathi or
/// Hindi. The language comes from the app or website that made the request. Emails are queued in the same save as
/// the change and sent by the email worker.
/// </summary>
public sealed class AccountEmails(IdentityDbContext db, EmailOptions options)
{
    public static string NormalizeLanguage(string? code)
    {
        var c = code?.Trim().ToLowerInvariant() ?? "en";
        if (c.Length > 2)
            c = c[..2];
        return c is "mr" or "hi" ? c : "en";
    }

    public string LoginUrl => $"{options.AppUrl.TrimEnd('/')}/login";

    public string ResetUrl(string token) => $"{options.AppUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(token)}";

    /// <summary>Someone created their own account.</summary>
    public void Welcome(string email, string? language) =>
        Queue(
            email,
            language,
            "account.welcome",
            "Welcome to Dwar",
            ["Hello,", "Your Dwar account for {{email}} is ready.", "Sign in to the Dwar app or website with this email address and the password you chose."],
            "Sign in",
            LoginUrl,
            "If you did not create this account, ignore this email or contact your society office."
        );

    /// <summary>An admin created the account: includes a link to choose a password, valid for <see cref="PasswordResetService.InviteLifetime"/>.</summary>
    public void AccountCreated(string email, string? language, string setPasswordToken) =>
        Queue(
            email,
            language,
            "account.created",
            "Your Dwar account is ready",
            [
                "Hello,",
                "An administrator created a Dwar account for {{email}}.",
                "Sign in with the password you were given, or choose your own password with the button below. The link works for 72 hours.",
            ],
            "Set your password",
            ResetUrl(setPasswordToken),
            "If you were not expecting this, contact your society office."
        );

    public void PasswordReset(string email, string? language, string token) =>
        Queue(
            email,
            language,
            "account.password_reset",
            "Reset your Dwar password",
            [
                "Hello,",
                "We received a request to reset the password for {{email}}.",
                "Choose a new password with the button below. The link works for 1 hour and can be used once.",
                "If you did not ask for this, ignore this email. Your password stays the same.",
            ],
            "Reset password",
            ResetUrl(token),
            "For your security, never share this link with anyone."
        );

    public void PasswordChanged(string email, string? language) =>
        Queue(
            email,
            language,
            "account.password_changed",
            "Your Dwar password was changed",
            ["Hello,", "The password for {{email}} was just changed.", "If this was not you, contact your society office right away."],
            "Sign in",
            LoginUrl,
            "This is an automatic security message from Dwar."
        );

    private void Queue(
        string email,
        string? language,
        string template,
        string subject,
        string[] paragraphs,
        string button,
        string url,
        string footer
    )
    {
        var lang = NormalizeLanguage(language);
        string T(string key) => Translate(key, lang).Replace("{{email}}", email);
        db.EmailMessages.Add(
            EmailComposer.Compose(email, null, template, $"Dwar · {T(subject)}", T(subject), paragraphs.Select(T).ToArray(), T(button), url, T(footer))
        );
    }

    internal static string Translate(string key, string language) =>
        language != "en" && Texts.TryGetValue(key, out var t) ? (language == "mr" ? t.Mr : t.Hi) : key;

    /// <summary>English text → (Marathi, Hindi). Keep {{email}} unchanged.</summary>
    internal static readonly Dictionary<string, (string Mr, string Hi)> Texts = new()
    {
        ["Hello,"] = ("नमस्कार,", "नमस्ते,"),
        ["Welcome to Dwar"] = ("Dwar मध्ये आपले स्वागत आहे", "Dwar में आपका स्वागत है"),
        ["Your Dwar account for {{email}} is ready."] = ("{{email}} साठी तुमचे Dwar खाते तयार आहे.", "{{email}} के लिए आपका Dwar खाता तैयार है."),
        ["Sign in to the Dwar app or website with this email address and the password you chose."] = (
            "हा ईमेल पत्ता आणि तुम्ही निवडलेला पासवर्ड वापरून Dwar ॲप किंवा वेबसाइटवर साइन इन करा.",
            "इस ईमेल पते और अपने चुने हुए पासवर्ड से Dwar ऐप या वेबसाइट पर साइन इन करें."
        ),
        ["Sign in"] = ("साइन इन करा", "साइन इन करें"),
        ["If you did not create this account, ignore this email or contact your society office."] = (
            "तुम्ही हे खाते तयार केले नसल्यास, हा ईमेल दुर्लक्षित करा किंवा तुमच्या सोसायटी कार्यालयाशी संपर्क साधा.",
            "अगर आपने यह खाता नहीं बनाया है, तो इस ईमेल को अनदेखा करें या अपने सोसाइटी कार्यालय से संपर्क करें."
        ),
        ["Your Dwar account is ready"] = ("तुमचे Dwar खाते तयार आहे", "आपका Dwar खाता तैयार है"),
        ["An administrator created a Dwar account for {{email}}."] = (
            "प्रशासकाने {{email}} साठी Dwar खाते तयार केले आहे.",
            "एक व्यवस्थापक ने {{email}} के लिए Dwar खाता बनाया है."
        ),
        ["Sign in with the password you were given, or choose your own password with the button below. The link works for 72 hours."] = (
            "तुम्हाला दिलेल्या पासवर्डने साइन इन करा, किंवा खालील बटण वापरून तुमचा स्वतःचा पासवर्ड निवडा. ही लिंक 72 तास चालेल.",
            "आपको दिए गए पासवर्ड से साइन इन करें, या नीचे दिए बटन से अपना पासवर्ड चुनें. यह लिंक 72 घंटे तक काम करेगा."
        ),
        ["Set your password"] = ("तुमचा पासवर्ड सेट करा", "अपना पासवर्ड सेट करें"),
        ["If you were not expecting this, contact your society office."] = (
            "तुम्हाला याची अपेक्षा नसल्यास, तुमच्या सोसायटी कार्यालयाशी संपर्क साधा.",
            "अगर आपको इसकी उम्मीद नहीं थी, तो अपने सोसाइटी कार्यालय से संपर्क करें."
        ),
        ["Reset your Dwar password"] = ("तुमचा Dwar पासवर्ड रीसेट करा", "अपना Dwar पासवर्ड रीसेट करें"),
        ["We received a request to reset the password for {{email}}."] = (
            "{{email}} चा पासवर्ड रीसेट करण्याची विनंती आम्हाला मिळाली.",
            "हमें {{email}} का पासवर्ड रीसेट करने का अनुरोध मिला है."
        ),
        ["Choose a new password with the button below. The link works for 1 hour and can be used once."] = (
            "खालील बटण वापरून नवीन पासवर्ड निवडा. ही लिंक 1 तास चालेल आणि एकदाच वापरता येईल.",
            "नीचे दिए बटन से नया पासवर्ड चुनें. यह लिंक 1 घंटे तक काम करेगा और एक ही बार इस्तेमाल हो सकता है."
        ),
        ["If you did not ask for this, ignore this email. Your password stays the same."] = (
            "तुम्ही ही विनंती केली नसल्यास, हा ईमेल दुर्लक्षित करा. तुमचा पासवर्ड बदलणार नाही.",
            "अगर आपने यह अनुरोध नहीं किया, तो इस ईमेल को अनदेखा करें. आपका पासवर्ड नहीं बदलेगा."
        ),
        ["Reset password"] = ("पासवर्ड रीसेट करा", "पासवर्ड रीसेट करें"),
        ["For your security, never share this link with anyone."] = (
            "तुमच्या सुरक्षिततेसाठी, ही लिंक कोणालाही देऊ नका.",
            "अपनी सुरक्षा के लिए, यह लिंक किसी के साथ साझा न करें."
        ),
        ["Your Dwar password was changed"] = ("तुमचा Dwar पासवर्ड बदलला", "आपका Dwar पासवर्ड बदल गया"),
        ["The password for {{email}} was just changed."] = ("{{email}} चा पासवर्ड आत्ताच बदलला गेला.", "{{email}} का पासवर्ड अभी बदला गया है."),
        ["If this was not you, contact your society office right away."] = (
            "हे तुम्ही केले नसल्यास, लगेच तुमच्या सोसायटी कार्यालयाशी संपर्क साधा.",
            "अगर यह आपने नहीं किया, तो तुरंत अपने सोसाइटी कार्यालय से संपर्क करें."
        ),
        ["This is an automatic security message from Dwar."] = ("हा Dwar कडून आलेला स्वयंचलित सुरक्षा संदेश आहे.", "यह Dwar का एक स्वचालित सुरक्षा संदेश है."),
    };
}
