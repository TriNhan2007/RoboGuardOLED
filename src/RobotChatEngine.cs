using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace RoboGuardOLED
{
    public class ChatTurn
    {
        public string Role { get; set; } // "user" or "model"
        public string Text { get; set; }
    }

    public class ChatReplyResult
    {
        public string ReplyText { get; set; }
        public OledMood Mood { get; set; }
        public Color AccentColor { get; set; }
        public VoiceClip FallbackClip { get; set; }
        public bool UsedCloudAi { get; set; }
        public string UpdatedUserName { get; set; }
        public string UpdatedBirthdayMmDd { get; set; }
        public VoiceTaskItem CreatedTask { get; set; }
        public int StartPomodoroMinutes { get; set; }
    }

    public static class RobotChatEngine
    {
        [DataContract]
        private class OpenAiMessage
        {
            [DataMember(Name = "role")] public string role { get; set; }
            [DataMember(Name = "content")] public string content { get; set; }
        }

        [DataContract]
        private class OpenAiRequest
        {
            [DataMember(Name = "model")] public string model { get; set; }
            [DataMember(Name = "messages")] public List<OpenAiMessage> messages { get; set; }
            [DataMember(Name = "temperature")] public double temperature { get; set; }
            [DataMember(Name = "max_tokens")] public int max_tokens { get; set; }
        }

        [DataContract]
        private class OpenAiChoice
        {
            [DataMember(Name = "message")] public OpenAiMessage message { get; set; }
        }

        [DataContract]
        private class OpenAiResponse
        {
            [DataMember(Name = "choices")] public List<OpenAiChoice> choices { get; set; }
        }

        [DataContract]
        private class GeminiInlineData
        {
            [DataMember(Name = "mimeType")] public string mimeType { get; set; }
            [DataMember(Name = "data")] public string data { get; set; }
        }

        [DataContract]
        private class GeminiPart
        {
            [DataMember(Name = "text", EmitDefaultValue = false)] public string text { get; set; }
            [DataMember(Name = "inlineData", EmitDefaultValue = false)] public GeminiInlineData inlineData { get; set; }
        }

        [DataContract]
        private class GeminiContent
        {
            [DataMember(Name = "role", EmitDefaultValue = false)] public string role { get; set; }
            [DataMember(Name = "parts", EmitDefaultValue = false)] public List<GeminiPart> parts { get; set; }
        }

        [DataContract]
        private class GeminiGenerationConfig
        {
            [DataMember(Name = "temperature")] public double temperature { get; set; }
            [DataMember(Name = "maxOutputTokens")] public int maxOutputTokens { get; set; }
        }

        [DataContract]
        private class GeminiRequest
        {
            [DataMember(Name = "systemInstruction", EmitDefaultValue = false)] public GeminiContent systemInstruction { get; set; }
            [DataMember(Name = "contents")] public List<GeminiContent> contents { get; set; }
            [DataMember(Name = "generationConfig", EmitDefaultValue = false)] public GeminiGenerationConfig generationConfig { get; set; }
        }

        [DataContract]
        private class GeminiCandidate
        {
            [DataMember(Name = "content")] public GeminiContent content { get; set; }
        }

        [DataContract]
        private class GeminiResponse
        {
            [DataMember(Name = "candidates")] public List<GeminiCandidate> candidates { get; set; }
        }

        [DataContract]
        private class WikiSummaryResponse
        {
            [DataMember(Name = "title")] public string title { get; set; }
            [DataMember(Name = "extract")] public string extract { get; set; }
        }

        private static string WithVi(string lang, string viText, string en, string zh, string ja, string ko, string de, string fr, string es)
        {
            string l = AppL10n.NormalizeCode(lang);
            if (l == "vi") return viText;
            string foreign = AppL10n.Pick(l, viText, en, zh, ja, ko, de, fr, es);
            if (string.IsNullOrWhiteSpace(viText)) return foreign;
            return foreign + " (" + viText + ")";
        }

        public static ChatReplyResult GenerateReply(string rawInput, RobotCharacter character, RecoveryData recovery, Random rng)
        {
            return GenerateSmartReply(rawInput, character, recovery, null, null, rng, false);
        }

        public static ChatReplyResult GenerateAttachmentReply(
            string rawInput,
            AiAttachment attachment,
            RobotCharacter character,
            RecoveryData recovery,
            AppConfig config,
            List<ChatTurn> history,
            bool allowNetworkLookup = true)
        {
            if (attachment == null)
                return GenerateSmartReply(rawInput, character, recovery, config, history, new Random(), allowNetworkLookup);

            string lang = config != null ? AppL10n.NormalizeCode(config.PreferredLanguage) : "vi";
            if (!string.IsNullOrEmpty(attachment.ExtractedText))
            {
                string userQ = string.IsNullOrWhiteSpace(rawInput)
                    ? AppL10n.Pick(lang,
                        "Hãy tóm tắt ngắn gọn và phân tích trọng tâm nội dung tệp đính kèm này bằng tiếng Việt.",
                        "Summarize clearly and highlight the key takeaways from this attached file in English.",
                        "请用简明清晰的中文总结并分析这份附件的核心要点。",
                        "添付ファイルの内容を簡潔に要約し、重要なポイントを日本語で教えてください。",
                        "첨부 파일의 핵심 내용을 한국어로 간결하고 명확하게 요약해 주세요.",
                        "Fasse die wichtigsten Punkte dieser angehängten Datei kurz auf Deutsch zusammen.",
                        "Résume brièvement les points essentiels de ce fichier joint en français.",
                        "Resume de forma clara los puntos clave de este archivo adjunto en español.")
                    : rawInput.Trim();
                string combinedPrompt = string.Format(
                    lang == "vi"
                        ? "Tệp đính kèm: {0} ({1})\n---\n{2}\n---\nCâu hỏi của người dùng: {3}"
                        : "Attached file: {0} ({1})\n---\n{2}\n---\nUser question: {3}",
                    attachment.DisplayName, attachment.KindLabel, attachment.ExtractedText, userQ);

                string apiKey = config != null ? (config.GeminiApiKey ?? "").Trim().Trim('"', '\'') : "";
                if (!allowNetworkLookup || string.IsNullOrEmpty(apiKey))
                {
                    return new ChatReplyResult
                    {
                        ReplyText = AppL10n.Pick(lang,
                            "Để AI đọc và phân tích tệp/ảnh/video đính kèm, bạn cần gắn Gemini API Key trước (bấm 'Gắn AI Key' ở góc trên khung chat).",
                            "Please add a Gemini API Key first (click 'AI Key' above) so I can read and analyze files, images, or videos.",
                            "请先点击上方“AI Key”填入 Gemini API Key，这样我才能为您读取并分析文件、图片或视频内容。",
                            "ファイル・画像・動画を解析するには、上部の「AI Key」から Gemini API キーを設定してください。",
                            "파일·이미지·동영상을 분석하려면 위쪽 'AI Key' 버튼에서 Gemini API 키를 먼저 등록해 주세요.",
                            "Bitte hinterlege zuerst oben einen Gemini API Key ('AI Key'), um Dateien oder Bilder auszuwerten.",
                            "Ajoute d'abord une clé API Gemini (bouton 'AI Key' ci-dessus) pour analyser fichiers et images.",
                            "Primero añade tu Gemini API Key (botón 'AI Key' arriba) para analizar archivos, fotos o videos."),
                        Mood = OledMood.CuriousTilt,
                        AccentColor = Color.FromArgb(251, 191, 36),
                        FallbackClip = VoiceClip.Safe2
                    };
                }
                return GenerateSmartReply(combinedPrompt, character, recovery, config, history, new Random(), allowNetworkLookup);
            }

            return GenerateMultimodalReply(
                rawInput, attachment.BinaryData, attachment.MimeType, character, recovery, config, history, allowNetworkLookup);
        }

        public static ChatReplyResult GenerateMultimodalReply(
            string rawInput,
            byte[] mediaBytes,
            string mediaMimeType,
            RobotCharacter character,
            RecoveryData recovery,
            AppConfig config,
            List<ChatTurn> history,
            bool allowNetworkLookup = true)
        {
            string lang = AppL10n.NormalizeCode(config != null ? config.PreferredLanguage : "vi");
            string apiKey = config != null ? (config.GeminiApiKey ?? "").Trim().Trim('"', '\'') : "";
            if (!allowNetworkLookup || string.IsNullOrEmpty(apiKey))
            {
                return new ChatReplyResult
                {
                    ReplyText = AppL10n.Pick(lang,
                        "Để Robot nghe trực tiếp Mic, đọc Ảnh/Video/PDF hoặc Camera, bạn cần gắn Gemini API Key trước (bấm nút 'Gắn AI Key' ở góc trên khung chat).",
                        "Please add a Gemini API Key first (click 'AI Key' above) so I can listen to voice recordings and analyze images, PDFs, or camera snapshots.",
                        "请先点击上方“AI Key”填入 Gemini API Key，这样我才能听懂语音并分析图片、PDF 或摄像头画面。",
                        "音声・画像・PDF・カメラを解析するには、まず上部の「AI Key」から Gemini API キーを設定してください。",
                        "음성·이미지·PDF·카메라를 분석하려면 먼저 상단 'AI Key'에서 Gemini API 키를 등록하세요.",
                        "Bitte gib zuerst oben deinen Gemini API Key ein ('AI Key'), damit ich Audio, Bilder und PDFs analysieren kann.",
                        "Ajoute d'abord ta clé API Gemini ('AI Key' ci-dessus) pour écouter ta voix et analyser images ou PDF.",
                        "Agrega primero tu Gemini API Key ('AI Key' arriba) para escuchar tu voz y analizar fotos o PDFs."),
                    Mood = OledMood.CuriousTilt,
                    AccentColor = Color.FromArgb(251, 191, 36),
                    FallbackClip = VoiceClip.Safe2
                };
            }

            if (mediaBytes == null || mediaBytes.Length == 0 || string.IsNullOrEmpty(mediaMimeType))
                return GenerateSmartReply(rawInput, character, recovery, config, history, new Random(), allowNetworkLookup);

            int streak = recovery != null ? recovery.GetCurrentCleanDays() : 0;
            int level = recovery != null ? recovery.GetLevel() : 0;
            int coins = recovery != null ? recovery.Coins : 0;
            int blocked = recovery != null ? recovery.BlockedAttemptsCount : 0;
            int bossHp = 100;
            int pendingQuests = 0;
            if (recovery != null)
            {
                JournalEntry today = recovery.GetOrCreateTodayEntry();
                bossHp = today.BossHpRemaining;
                var allQuests = RpgCatalog.GetDailyQuestsForDate(DateTime.Now);
                for (int i = 0; i < allQuests.Count; i++)
                    if (!today.CompletedQuests.Contains(allQuests[i].Id)) pendingQuests++;
            }

            string userName = config != null ? (config.UserDisplayName ?? "").Trim() : "";
            string prompt = (rawInput ?? "").Trim();
            if (string.IsNullOrEmpty(prompt))
            {
                if (mediaMimeType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
                    prompt = AppL10n.Pick(lang,
                        "Người dùng vừa nói trong đoạn audio đính kèm. Hãy nghe hiểu chính xác và trả lời THẲNG vào trọng tâm bằng tiếng Việt trong 1-4 câu ngắn.",
                        "The user just spoke in this attached audio recording. Listen carefully and respond directly and concisely in 1-4 natural sentences.",
                        "用户刚刚发送了一段语音录音。请仔细听清并用 1-4 句自然简练的中文直接回答重点。",
                        "ユーザーが音声メッセージを送信しました。正確に聞き取り、簡潔に1〜4文の日本語で直接回答してください。",
                        "사용자가 음성 녹음을 보냈습니다. 정확히 듣고 1~4문장의 자연스러운 한국어로 핵심만 답변하세요.",
                        "Der Nutzer hat eine Sprachnachricht gesendet. Höre genau zu und antworte direkt in 1–4 knappen deutschen Sätzen.",
                        "L'utilisateur vient d'envoyer un message vocal. Écoute bien et réponds directement en 1 à 4 phrases concises en français.",
                        "El usuario acaba de enviar un audio de voz. Escucha con atención y responde directo en 1-4 frases claras en español.");
                else if (mediaMimeType.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
                    prompt = AppL10n.Pick(lang,
                        "Hãy xem video đính kèm và tóm tắt hoặc trả lời trọng tâm những gì diễn ra trong video bằng tiếng Việt (1-5 câu ngắn).",
                        "Watch the attached video and summarize or answer concisely in 1-5 clear English sentences.",
                        "请观看附件视频，并用 1-5 句简练中文总结重点或回答相关内容。",
                        "添付の動画を確認し、内容を1〜5文の分かりやすい日本語で要約・回答してください。",
                        "첨부된 동영상을 보고 핵심 내용을 1~5문장의 한국어로 요약해 주세요.",
                        "Schau dir das Video an und fasse die Kernaussage in 1–5 deutschen Sätzen zusammen.",
                        "Regarde la vidéo jointe et résume l'essentiel en 1 à 5 phrases en français.",
                        "Mira el video adjunto y resume lo más importante en 1-5 frases en español.");
                else if (string.Equals(mediaMimeType, "application/pdf", StringComparison.OrdinalIgnoreCase))
                    prompt = AppL10n.Pick(lang,
                        "Hãy đọc tài liệu PDF đính kèm và tóm tắt nội dung chính bằng tiếng Việt ngắn gọn, rõ ràng.",
                        "Read this attached PDF and give a clear, concise English summary of its key points.",
                        "请阅读附件 PDF 文档，并用简明中文总结核心内容。",
                        "添付されたPDFを読み、重要ポイントを分かりやすい日本語で要約してください。",
                        "첨부된 PDF 문서를 읽고 핵심 내용을 명확한 한국어로 요약해 주세요.",
                        "Lies dieses PDF-Dokument und fasse die wichtigsten Punkte kurz auf Deutsch zusammen.",
                        "Lis ce PDF joint et résume clairement les points clés en français.",
                        "Lee este PDF adjunto y resume brevemente los puntos clave en español.");
                else
                    prompt = AppL10n.Pick(lang,
                        "Hãy xem ảnh đính kèm và mô tả / giải đáp trọng tâm bằng tiếng Việt trong 1-5 câu ngắn.",
                        "Inspect this attached image and answer directly and concisely in 1-5 English sentences.",
                        "请查看附件图片，并用 1-5 句简明中文直接回答核心内容。",
                        "添付画像を確認し、1〜5文の簡潔な日本語で説明・回答してください。",
                        "첨부된 이미지를 보고 핵심 내용을 1~5문장의 한국어로 답해주세요.",
                        "Sieh dir das angehängte Bild an und antworte prägnant in 1–5 Sätzen auf Deutsch.",
                        "Examine l'image jointe et réponds de façon directe en 1 à 5 phrases en français.",
                        "Observa la imagen adjunta y responde directamente en 1-5 frases claras en español.");
            }

            bool socratic = config != null && config.SocraticTutorMode;
            string persona = config != null && !string.IsNullOrEmpty(config.ActiveRolePersona) ? config.ActiveRolePersona : "Bạn thân";
            string aiError;
            string aiText = TryCallGeminiMultimodal(
                apiKey, prompt, mediaBytes, mediaMimeType,
                character, userName, streak, level, coins, bossHp, pendingQuests, blocked, history, socratic, lang, persona, out aiError);

            if (!string.IsNullOrEmpty(aiText))
            {
                return new ChatReplyResult
                {
                    ReplyText = aiText,
                    Mood = OledMood.SparkleStar,
                    AccentColor = Color.FromArgb(0, 240, 255),
                    FallbackClip = VoiceClip.Safe1,
                    UsedCloudAi = true
                };
            }

            return new ChatReplyResult
            {
                ReplyText = string.IsNullOrEmpty(aiError)
                    ? "Không gửi được ảnh/âm thanh tới Gemini AI. Bạn kiểm tra lại mạng hoặc AI Key nhé."
                    : ("Lỗi gửi Media tới Gemini AI: " + aiError),
                Mood = OledMood.CuriousTilt,
                AccentColor = Color.FromArgb(251, 191, 36),
                FallbackClip = VoiceClip.Safe2
            };
        }

        public static ChatReplyResult GenerateSmartReply(
            string rawInput,
            RobotCharacter character,
            RecoveryData recovery,
            AppConfig config,
            List<ChatTurn> history,
            Random rng,
            bool allowNetworkLookup = true)
        {
            string inputTrim = (rawInput ?? "").Trim();
            string norm = ContentDetector.NormalizeText(inputTrim);

            int streak = recovery != null ? recovery.GetCurrentCleanDays() : 0;
            int level = recovery != null ? recovery.GetLevel() : 0;
            int coins = recovery != null ? recovery.Coins : 0;
            int blocked = recovery != null ? recovery.BlockedAttemptsCount : 0;
            string botName = character.ToString();
            int bossHp = 100;
            int pendingQuests = 0;
            if (recovery != null)
            {
                JournalEntry today = recovery.GetOrCreateTodayEntry();
                bossHp = today.BossHpRemaining;
                var allQuests = RpgCatalog.GetDailyQuestsForDate(DateTime.Now);
                for (int i = 0; i < allQuests.Count; i++)
                    if (!today.CompletedQuests.Contains(allQuests[i].Id)) pendingQuests++;
            }

            string userName = config != null ? (config.UserDisplayName ?? "").Trim() : "";
            string lang = AppL10n.NormalizeCode(config != null ? config.PreferredLanguage : "vi");

            // 1. User explicitly tells Robot their name
            string learnedName = TryExtractDeclaredName(inputTrim);
            if (!string.IsNullOrEmpty(learnedName))
            {
                return new ChatReplyResult
                {
                    ReplyText = WithVi(lang,
                        string.Format("Rõ rồi! Mình đã nhớ tên bạn là {0}. Từ giờ bạn cần hỏi gì cứ nói thẳng trọng tâm nhé!", learnedName),
                        string.Format("Got it! I'll remember your name is {0}. Ask me anything anytime!", learnedName),
                        string.Format("好的！我已经记住你的名字是 {0} 了。随时问我任何问题！", learnedName),
                        string.Format("了解！あなたの名前は「{0}」として覚えました。何でも聞いてね！", learnedName),
                        string.Format("알겠어요! 당신의 이름은 {0}님으로 기억할게요. 무엇이든 물어보세요!", learnedName),
                        string.Format("Alles klar! Ich merke mir deinen Namen: {0}. Frag mich jederzeit!", learnedName),
                        string.Format("Compris ! Je retiens que tu t'appelles {0}. Pose-moi tes questions !", learnedName),
                        string.Format("¡Entendido! Recordaré que te llamas {0}. ¡Pregúntame lo que quieras!", learnedName)),
                    Mood = OledMood.HappyWink,
                    AccentColor = Color.FromArgb(0, 240, 255),
                    FallbackClip = VoiceClip.CheckinOk,
                    UpdatedUserName = learnedName
                };
            }

            // 1b. Learn user birthday
            string bday = TryExtractBirthday(inputTrim);
            if (!string.IsNullOrEmpty(bday))
            {
                return new ChatReplyResult
                {
                    ReplyText = WithVi(lang,
                        string.Format("Đã nhớ ngày sinh nhật của bạn là {0}! Đến ngày đó mình sẽ chúc mừng bạn nha.", bday),
                        string.Format("Saved! I'll remember your birthday on {0} and celebrate with you!", bday),
                        string.Format("记下啦！你的生日是 {0}，到时候我会祝你生日快乐的！", bday),
                        string.Format("覚えました！お誕生日は {0} ですね。当日お祝いしますよ！", bday),
                        string.Format("저장했어요! 생일이 {0}이시군요. 그날 꼭 축하해 드릴게요!", bday),
                        string.Format("Gespeichert! Dein Geburtstag ist am {0} — ich feiere dann mit dir!", bday),
                        string.Format("Noté ! Ton anniversaire est le {0}, je te le souhaiterai avec joie !", bday),
                        string.Format("¡Guardado! Recordaré tu cumpleaños el {0} para celebrarlo contigo.", bday)),
                    Mood = OledMood.LoveHeart,
                    AccentColor = Color.FromArgb(244, 114, 182),
                    FallbackClip = VoiceClip.CheckinOk,
                    UpdatedBirthdayMmDd = bday
                };
            }

            // 1c. Voice/Text to Task
            VoiceTaskItem newTask = TryExtractVoiceTask(inputTrim);
            if (newTask != null)
            {
                string dueTxt = string.IsNullOrEmpty(newTask.DueTimeHm) ? "" : (" (" + newTask.DueTimeHm + ")");
                return new ChatReplyResult
                {
                    ReplyText = WithVi(lang,
                        string.Format("Đã thêm việc cần làm: '{0}'{1}.", newTask.Title, dueTxt),
                        string.Format("Added to-do reminder: '{0}'{1}.", newTask.Title, dueTxt),
                        string.Format("已添加待办提醒：“{0}”{1}。", newTask.Title, dueTxt),
                        string.Format("タスクを追加しました：「{0}」{1}。", newTask.Title, dueTxt),
                        string.Format("할 일 알림을 추가했어요: '{0}'{1}.", newTask.Title, dueTxt),
                        string.Format("Aufgabe hinzugefügt: '{0}'{1}.", newTask.Title, dueTxt),
                        string.Format("Tâche ajoutée : '{0}'{1}.", newTask.Title, dueTxt),
                        string.Format("Tarea añadida: '{0}'{1}.", newTask.Title, dueTxt)),
                    Mood = OledMood.CheeringJoy,
                    AccentColor = Color.FromArgb(52, 211, 153),
                    FallbackClip = VoiceClip.CheckinOk,
                    CreatedTask = newTask
                };
            }

            // 1d. Start Pomodoro focus timer from chat
            int pomoMins = TryExtractPomodoroMinutes(norm);
            if (pomoMins > 0)
            {
                return new ChatReplyResult
                {
                    ReplyText = WithVi(lang,
                        string.Format("Bắt đầu phiên tập trung Pomodoro {0} phút! Đồng hồ đã hiện ngay trên màn hình OLED.", pomoMins),
                        string.Format("Starting a {0}-minute Pomodoro focus session! Timer is live on the OLED screen.", pomoMins),
                        string.Format("开始 {0} 分钟番茄钟专注！倒计时已实时显示在 OLED 屏幕上。", pomoMins),
                        string.Format("{0}分間のポモドーロ集中を開始します！OLED画面にタイマーを表示しました。", pomoMins),
                        string.Format("{0}분 뽀모도로 집중 세션을 시작합니다! OLED 화면에 타이머가 표시됩니다.", pomoMins),
                        string.Format("Starte eine {0}-Minuten-Pomodoro-Fokusphase! Timer läuft auf dem OLED.", pomoMins),
                        string.Format("Début d'une session Pomodoro de {0} minutes ! Le chrono est sur l'OLED.", pomoMins),
                        string.Format("¡Iniciando sesión Pomodoro de {0} minutos! El temporizador está en el OLED.", pomoMins)),
                    Mood = OledMood.DeterminedFire,
                    AccentColor = Color.FromArgb(251, 146, 60),
                    FallbackClip = VoiceClip.Mot4,
                    StartPomodoroMinutes = pomoMins
                };
            }

            // 2. Direct personal identity question
            if (ContainsAny(norm, "ten toi la gi", "toi ten gi", "minh ten gi", "ten minh la gi",
                "biet ten toi", "biet ten minh", "toi ten la gi", "ten cua toi", "bi mat ten",
                "what is my name", "who am i", "我叫什么", "我的名字", "わたしのなまえ", "私の名前", "내 이름", "wie heiße ich", "mon nom", "cómo me llamo"))
            {
                string direct = !string.IsNullOrEmpty(userName)
                    ? WithVi(lang,
                        string.Format("Tên bạn là {0}.", userName),
                        string.Format("Your name is {0}.", userName),
                        string.Format("你的名字是 {0}。", userName),
                        string.Format("あなたの名前は {0} です。", userName),
                        string.Format("당신의 이름은 {0}입니다.", userName),
                        string.Format("Dein Name ist {0}.", userName),
                        string.Format("Tu t'appelles {0}.", userName),
                        string.Format("Te llamas {0}.", userName))
                    : WithVi(lang,
                        string.Format("Chưa — bạn chưa nói tên cho mình biết (tài khoản Windows trên máy đang là '{0}'). Bạn muốn mình gọi tên gì thì nhắn 'Tên tôi là ...' nhé.", Environment.UserName),
                        string.Format("You haven't told me your name yet (Windows account is '{0}'). Tell me 'My name is ...' so I can remember it!", Environment.UserName),
                        string.Format("你还没告诉我你的名字呢（当前 Windows 账户名为 “{0}”）。你可以发“我叫...”让我记住。", Environment.UserName),
                        string.Format("まだお名前を教えてもらっていません（Windowsアカウント: {0}）。「私の名前は...」と送ってくださいね。", Environment.UserName),
                        string.Format("아직 이름을 알려주지 않으셨어요 (Windows 계정: '{0}'). '내 이름은 ...'이라고 말해 주세요!", Environment.UserName),
                        string.Format("Du hast mir deinen Namen noch nicht genannt (Windows-Konto '{0}'). Schreib 'Ich heiße ...'!", Environment.UserName),
                        string.Format("Tu ne m'as pas encore dit ton prénom (compte Windows '{0}'). Dis-moi 'Je m'appelle ...' !", Environment.UserName),
                        string.Format("Aún no me dices tu nombre (cuenta de Windows '{0}'). ¡Dime 'Me llamo ...'!", Environment.UserName));
                return new ChatReplyResult
                {
                    ReplyText = direct,
                    Mood = OledMood.CuriousTilt,
                    AccentColor = Color.FromArgb(0, 240, 255),
                    FallbackClip = VoiceClip.Safe1
                };
            }

            // 3. Direct Robot identity
            if (ContainsAny(norm, "ban ten gi", "ten cua ban", "ten may la gi", "ban la ai", "may la ai",
                "what is your name", "who are you", "你叫什么", "你是谁", "あなたは誰", "お名前", "누구세요", "너는 누구", "wer bist du", "qui es-tu", "quién eres"))
            {
                return new ChatReplyResult
                {
                    ReplyText = WithVi(lang,
                        string.Format("Mình là {0} (RoboGuard OLED) — trợ lý bảo vệ tập trung 24/7 trên laptop của bạn.", botName),
                        string.Format("I'm {0} (RoboGuard OLED) — your 24/7 focus guardian and companion.", botName),
                        string.Format("我是 {0}（RoboGuard OLED）— 全天候陪伴你的专注守护助手。", botName),
                        string.Format("私は {0}（RoboGuard OLED）— 24時間あなたの集中を守る相棒です。", botName),
                        string.Format("저는 {0} (RoboGuard OLED) — 24시간 집중을 지켜주는 AI 파트너입니다.", botName),
                        string.Format("Ich bin {0} (RoboGuard OLED) — dein Fokus-Wächter rund um die Uhr.", botName),
                        string.Format("Je suis {0} (RoboGuard OLED) — ton gardien de concentration 24h/24.", botName),
                        string.Format("Soy {0} (RoboGuard OLED) — tu guardián de enfoque 24/7 en el portátil.", botName)),
                    Mood = OledMood.CoolSunglasses,
                    AccentColor = Color.FromArgb(0, 240, 255),
                    FallbackClip = RobotVoice.GetCharacterIntroClip(character)
                };
            }

            // 4. Exact current time / date
            if (ContainsAny(norm, "may gio", "gio roi", "bay gio la may gio", "hom nay ngay may", "ngay bao nhieu", "thu may",
                "what time", "today date", "what day", "几点", "几号", "星期几", "何時", "何日", "몇 시", "며칠", "wie spät", "quelle heure", "qué hora"))
            {
                DateTime now = DateTime.Now;
                string[] thuVn = new string[] { "Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };
                string[] thuZh = new string[] { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" };
                string viTime = string.Format("Bây giờ là {0:HH:mm}, {1} ngày {0:dd/MM/yyyy}.", now, thuVn[(int)now.DayOfWeek]);
                string timeReply;
                switch (lang)
                {
                    case "zh": timeReply = string.Format("现在是 {0:yyyy年MM月dd日} {1} {0:HH:mm}。", now, thuZh[(int)now.DayOfWeek]) + " (" + viTime + ")"; break;
                    case "ja": timeReply = string.Format("現在は {0:yyyy年MM月dd日 HH:mm} です。", now) + " (" + viTime + ")"; break;
                    case "ko": timeReply = string.Format("현재 시각은 {0:yyyy년 MM월 dd일 HH:mm}입니다.", now) + " (" + viTime + ")"; break;
                    case "de": timeReply = string.Format("Es ist aktuell {0:HH:mm} Uhr am {0:dd.MM.yyyy}.", now) + " (" + viTime + ")"; break;
                    case "fr": timeReply = string.Format("Il est actuellement {0:HH:mm}, le {0:dd/MM/yyyy}.", now) + " (" + viTime + ")"; break;
                    case "es": timeReply = string.Format("Son las {0:HH:mm} del {0:dd/MM/yyyy}.", now) + " (" + viTime + ")"; break;
                    case "en": timeReply = string.Format("It is currently {0:HH:mm} on {0:dddd, MMM dd, yyyy}.", now) + " (" + viTime + ")"; break;
                    default: timeReply = viTime; break;
                }
                return new ChatReplyResult
                {
                    ReplyText = timeReply,
                    Mood = OledMood.ChillCalm,
                    AccentColor = Color.FromArgb(52, 211, 153),
                    FallbackClip = VoiceClip.Safe1
                };
            }

            // 5. Simple exact arithmetic expression
            string mathAns;
            if (TryEvaluateMathQuestion(inputTrim, out mathAns))
            {
                return new ChatReplyResult
                {
                    ReplyText = mathAns,
                    Mood = OledMood.SparkleStar,
                    AccentColor = Color.FromArgb(250, 204, 21),
                    FallbackClip = VoiceClip.QuestDone
                };
            }

            // 6. Cloud Gemini AI + Backup AI failover (Groq / OpenAI)
            string apiKey = config != null ? (config.GeminiApiKey ?? "").Trim().Trim('"', '\'') : "";
            string backupProv = config != null ? (config.BackupAiProvider ?? "None") : "None";
            string backupKey = config != null ? (config.BackupAiApiKey ?? "").Trim().Trim('"', '\'') : "";
            bool socratic = config != null && config.SocraticTutorMode;
            string persona = config != null && !string.IsNullOrEmpty(config.ActiveRolePersona) ? config.ActiveRolePersona : "Bạn thân";
            string aiError = "";
            if (allowNetworkLookup && (!string.IsNullOrEmpty(apiKey) || (!string.IsNullOrEmpty(backupKey) && backupProv != "None")))
            {
                string aiText = "";
                if (!string.IsNullOrEmpty(apiKey))
                {
                    aiText = TryCallGeminiMultimodal(
                        apiKey, inputTrim, null, null,
                        character, userName, streak, level, coins, bossHp, pendingQuests, blocked, history, socratic, lang, persona, out aiError);
                }
                if (string.IsNullOrEmpty(aiText) && !string.IsNullOrEmpty(backupKey) && backupProv != "None")
                {
                    aiText = TryCallBackupOpenAiCompatible(
                        backupProv, backupKey, inputTrim, character, userName, streak, level, coins, bossHp, pendingQuests, blocked, history, socratic, lang, out aiError);
                }
                if (!string.IsNullOrEmpty(aiText))
                {
                    return new ChatReplyResult
                    {
                        ReplyText = aiText,
                        Mood = OledMood.SparkleStar,
                        AccentColor = Color.FromArgb(0, 240, 255),
                        FallbackClip = VoiceClip.Safe1,
                        UsedCloudAi = true
                    };
                }
            }

            // 7. Specific App / RPG / Recovery intents
            if (ContainsAny(norm, "chuoi sach", "nhiem vu", "cap do", "tien vang", "gold", "hao quang", "boss", "thong ke", "tien do",
                "streak", "quest", "stats", "level", "连续", "任务", "等级", "金币", "状态", "クエスト", "連続", "퀘스트", "연속", "rang", "quêtes", "racha", "misiones"))
            {
                return new ChatReplyResult
                {
                    ReplyText = WithVi(lang,
                        string.Format("Trạng thái hiện tại: Cấp {0}, chuỗi {1} ngày sạch, ví {2} Gold, đã chặn {3} lần vi phạm, còn {4} nhiệm vụ hôm nay (Boss {5}/100 HP).", level, streak, coins, blocked, pendingQuests, bossHp),
                        string.Format("Live RPG Status: Level {0}, {1}-day clean streak, {2} Gold, {3} blocks, {4} quests left today (Boss HP {5}/100).", level, streak, coins, blocked, pendingQuests, bossHp),
                        string.Format("当前状态：等级 {0}，连续清醒 {1} 天，钱包 {2} 金币，已拦截 {3} 次违规，今日剩余 {4} 项任务（Boss 血量 {5}/100）。", level, streak, coins, blocked, pendingQuests, bossHp),
                        string.Format("現在ステータス：Lv {0}、クリーン連続 {1} 日、所持 {2} G、ブロック {3} 回、残りクエスト {4} 件 (Boss HP {5}/100)。", level, streak, coins, blocked, pendingQuests, bossHp),
                        string.Format("현재 상태: 레벨 {0}, 클린 연속 {1}일, 보유 {2} 골드, 차단 {3}회, 남은 퀘스트 {4}개 (Boss HP {5}/100).", level, streak, coins, blocked, pendingQuests, bossHp),
                        string.Format("RPG-Status: Level {0}, {1} saubere Tage, {2} Gold, {3} Sperren, noch {4} Quests (Boss LP {5}/100).", level, streak, coins, blocked, pendingQuests, bossHp),
                        string.Format("Statut RPG : Niveau {0}, série {1} j, {2} Or, {3} blocages, {4} quêtes restantes (PV Boss {5}/100).", level, streak, coins, blocked, pendingQuests, bossHp),
                        string.Format("Estado RPG: Nivel {0}, racha {1} d, {2} Oro, {3} bloqueos, {4} misiones hoy (PS Jefe {5}/100).", level, streak, coins, blocked, pendingQuests, bossHp)),
                    Mood = OledMood.SparkleStar,
                    AccentColor = Color.FromArgb(250, 204, 21),
                    FallbackClip = VoiceClip.StreakUp
                };
            }

            if (ContainsAny(norm, "them xem", "muon xem 18", "kho chiu", "cam do", "kich thich", "buon chan", "co don", "stress",
                "urge", "craving", "tempt", "难受", "诱惑", "无聊", "冲动", "忍不住", "つらい", "誘惑", "힘들", "충동", "drang", "versuchung", "tentation", "impulso", "tentación"))
            {
                return new ChatReplyResult
                {
                    ReplyText = WithVi(lang,
                        string.Format("Cách cắt cơn nhanh nhất lúc này: (1) Đứng dậy rời màn hình 3 phút uống nước, (2) Mở 'Động vật cute' hoặc Hít thở 4-4-6 trên OLED. Bạn đã giữ {0} ngày sạch rồi, đừng phá chuỗi nhé.", streak),
                        string.Format("Quick urge reset right now: (1) Step away for 3 min and drink water, (2) Open 'Cute Pets' or a 5m focus mini-game on OLED. You already built {0} clean days — protect it!", streak),
                        string.Format("立刻缓解冲动的方法：(1) 离开屏幕 3 分钟喝杯水，(2) 打开“萌宠图库”或 OLED 5分钟专注小游戏。你已经坚持了 {0} 天，保护好它！", streak),
                        string.Format("今すぐの衝動リセット：(1) 画面から離れて3分間水を飲む、(2)「癒やし動物」か5分ミニゲームを開く。{0}日の継続を守ろう！", streak),
                        string.Format("즉시 충동 진정: (1) 3분간 자리에서 일어나 물 마시기, (2) '귀여운 동물' 또는 5분 게임 열기. {0}일 기록을 지켜내세요!", streak),
                        string.Format("Sofort-Hilfe bei Drang: (1) 3 Min. aufstehen & Wasser trinken, (2) 'Süße Tiere' oder 5m-Spiel öffnen. Schütze deine {0} sauberen Tage!", streak),
                        string.Format("Anti-pulsion immédiat : (1) Boire de l'eau 3 min loin de l'écran, (2) Ouvrir 'Animaux' ou un mini-jeu 5m. Protège tes {0} jours propres !", streak),
                        string.Format("Reinicio rápido: (1) Aléjate 3 min y bebe agua, (2) Abre 'Mascotas' o un minijuego de 5m. ¡Protege tus {0} días limpios!", streak)),
                    Mood = OledMood.LoveHeart,
                    AccentColor = Color.FromArgb(244, 114, 182),
                    FallbackClip = VoiceClip.SosBreathe
                };
            }

            if (ContainsAny(norm, "mat tap trung", "kho tap trung", "tri hoan", "buon ngu", "distract", "focus", "procrastinat", "分心", "专注", "拖延", "集中できない", "집중 안", "konzentr", "concentr", "enfoque"))
            {
                return new ChatReplyResult
                {
                    ReplyText = WithVi(lang,
                        "Hãy đóng hết tab ngoài luồng, chọn đúng 1 việc nhỏ nhất và làm liên tục 15 phút không chạm điện thoại. Xong việc đó bạn sẽ vào guồng ngay.",
                        "Close unrelated tabs, pick one tiny task, and lock in for 15 phone-free minutes. Once you start, momentum takes over.",
                        "请关掉无关标签页，只选最小的一件事，放下手机专注做 15 分钟。一旦开始，状态马上就回来了！",
                        "無関係なタブを閉じ、一番小さな作業を1つ選んでスマホに触らず15分集中しよう。始めれば勢いに乗れます！",
                        "관련 없는 탭을 모두 닫고 가장 작은 일 하나만 골라 휴대폰 없이 15분만 집중해 보세요. 바로 탄력이 붙을 거예요!",
                        "Schließe unnötige Tabs, wähle eine kleine Aufgabe und arbeite 15 Minuten ohne Handy. Der Flow kommt von selbst!",
                        "Ferme les onglets inutiles, choisis une petite tâche et fonce 15 minutes sans téléphone. L'élan viendra tout seul !",
                        "Cierra pestañas extra, elige una tarea pequeña y enfócate 15 minutos sin móvil. ¡El ritmo llegará solo!"),
                    Mood = OledMood.DeterminedFire,
                    AccentColor = Color.FromArgb(251, 146, 60),
                    FallbackClip = VoiceClip.Mot4
                };
            }

            if (ContainsAny(norm, "telegram", "folder", "task manager", "end task", "thoat app", "tam nghi", "im lang", "静音", "暂停", "ミュート", "음소거"))
            {
                return new ChatReplyResult
                {
                    ReplyText = WithVi(lang,
                        "RoboGuard bảo vệ toàn laptop (trình duyệt, Telegram/app chat, trình xem ảnh, folder Explorer nhạy cảm). Muốn nghỉ 5p dùng Sleep, còn tắt tiếng nhanh bấm 'Im lặng'.",
                        "RoboGuard protects across your laptop (browsers, Telegram/chat apps, viewers, sensitive folders). Use Mute for silent mode, or Sleep 5m for a short break.",
                        "RoboGuard 全面守护你的笔记本（浏览器、聊天软件、图片查看器、敏感文件夹）。想安静可点击“静音”，临时休息可使用“休眠”。",
                        "RoboGuardはPC全体（ブラウザ・チャット・フォルダ）を守ります。消音にはミュート、休憩には5分スリープを使ってください。",
                        "RoboGuard가 노트북 전체(브라우저, 채팅 앱, 폴더)를 보호합니다. 조용히 하려면 음소거, 잠깐 쉬려면 5분 휴식을 쓰세요.",
                        "RoboGuard schützt den gesamten Laptop (Browser, Messenger, Ordner). Nutze Stumm für Ruhe oder Schlaf 5m.",
                        "RoboGuard protège tout le PC (navigateurs, messageries, dossiers). Utilise Silence ou Pause 5m.",
                        "RoboGuard protege todo tu portátil (navegadores, chats, carpetas). Usa Silencio o Dormir 5m."),
                    Mood = OledMood.Guarding,
                    AccentColor = Color.FromArgb(56, 189, 248),
                    FallbackClip = VoiceClip.Safe2
                };
            }

            string normGreet = norm.Trim('!', '.', '?', ' ', '。', '！', '~', ',');
            if (normGreet == "chao" || normGreet == "xin chao" || normGreet == "hello" || normGreet == "hi" || normGreet == "alo" || normGreet == "hey" ||
                normGreet == "你好" || normGreet == "嗨" || normGreet == "こんにちは" || normGreet == "안녕하세요" || normGreet == "hallo" || normGreet == "bonjour" || normGreet == "hola")
            {
                string uTok = string.IsNullOrEmpty(userName) ? "" : (" " + userName);
                string greet = WithVi(lang,
                    string.Format("Chào{1}! Mình là {0}. Bạn cần hỏi hay làm việc gì cứ nói thẳng nhé.", botName, uTok),
                    string.Format("Hey{1}! I'm {0} — ready to help you stay sharp today!", botName, uTok),
                    string.Format("你好{1}！我是 {0}，今天有什么需要我帮忙或想专注的事？", botName, uTok),
                    string.Format("こんにちは{1}！私は {0} です。今日も一緒に集中しましょう！", botName, uTok),
                    string.Format("안녕하세요{1}! 저는 {0}이에요. 오늘 무엇을 도와드릴까요?", botName, uTok),
                    string.Format("Hallo{1}! Ich bin {0} — bereit, deinen Fokus zu unterstützen!", botName, uTok),
                    string.Format("Bonjour{1} ! Je suis {0} — prêt à t'aider à rester focus !", botName, uTok),
                    string.Format("¡Hola{1}! Soy {0} — ¡listo para ayudarte a concentrarte hoy!", botName, uTok));
                return new ChatReplyResult
                {
                    ReplyText = greet,
                    Mood = OledMood.HappyWink,
                    AccentColor = Color.FromArgb(0, 240, 255),
                    FallbackClip = VoiceClip.Welcome
                };
            }

            if (ContainsAny(norm, "cam on", "thank", "ok", "谢谢", "感谢", "ありがとう", "감사", "danke", "merci", "gracias"))
            {
                return new ChatReplyResult
                {
                    ReplyText = WithVi(lang,
                        "Không có gì! Cần gì bạn cứ hỏi tiếp nhé.",
                        "You're very welcome! Ask anytime you need support.",
                        "不客气！随时需要帮忙都可以问我哦。",
                        "どういたしまして！いつでも気軽に聞いてくださいね。",
                        "천만에요! 필요할 때 언제든 물어보세요.",
                        "Sehr gerne! Frag mich jederzeit, wenn du Hilfe brauchst.",
                        "Avec plaisir ! N'hésite pas si tu as d'autres questions.",
                        "¡De nada! Pregúntame siempre que necesites apoyo."),
                    Mood = OledMood.HappyWink,
                    AccentColor = Color.FromArgb(52, 211, 153),
                    FallbackClip = VoiceClip.Safe1
                };
            }

            // 8. Zero-Key Factual Lookup via Wikipedia
            if (allowNetworkLookup && LooksLikeFactualQuery(norm, inputTrim))
            {
                string wikiAnswer = TryLookupVietnameseWikipedia(inputTrim);
                if (!string.IsNullOrEmpty(wikiAnswer))
                {
                    return new ChatReplyResult
                    {
                        ReplyText = wikiAnswer,
                        Mood = OledMood.CuriousTilt,
                        AccentColor = Color.FromArgb(56, 189, 248),
                        FallbackClip = VoiceClip.Safe1
                    };
                }
            }

            // 9. Honest, zero-fluff response
            string fallbackMsg;
            if (string.IsNullOrEmpty(apiKey))
            {
                fallbackMsg = WithVi(lang,
                    "Câu này cần AI phân tích ngữ cảnh, nhưng bạn chưa gắn Gemini API Key. Bấm nút 'Gắn AI Key' ở góc trên khung chat để dán key miễn phí — gắn xong mình sẽ trả lời thẳng trọng tâm mọi câu hỏi như trợ lý AI thực thụ!",
                    "This question needs cloud AI reasoning, and no Gemini API Key is set yet. Click 'AI Key' at the top of Chat to paste your free key for full AI answers.",
                    "此问题需要云端 AI 推理，但尚未设置 Gemini API Key。请点击聊天栏上方的“AI Key”粘贴免费密钥即可启用智能对话。",
                    "この質問にはAI推論が必要ですが Gemini API キーが未設定です。チャット上部の「AI Key」から無料キーを設定してください。",
                    "이 질문은 클라우드 AI 추론이 필요하지만 Gemini API 키가 없습니다. 상단 'AI Key'에서 무료 키를 입력하세요.",
                    "Für diese Frage ist ein Gemini API Key nötig. Klicke oben auf 'AI Key', um deinen kostenlosen Key einzufügen.",
                    "Cette question nécessite une clé API Gemini. Clique sur 'AI Key' en haut du chat pour coller ta clé gratuite.",
                    "Esta pregunta requiere IA en la nube. Haz clic arriba en 'AI Key' para pegar tu clave gratuita de Gemini.");
            }
            else
            {
                fallbackMsg = string.IsNullOrEmpty(aiError)
                    ? WithVi(lang,
                        "Hiện chưa kết nối được máy chủ Gemini AI. Bạn kiểm tra lại mạng hoặc bấm 'AI: Đã bật' để kiểm tra lại Key nhé.",
                        "Could not reach Gemini AI right now. Please check your internet or click 'AI: On' to verify your API Key.",
                        "暂时无法连接 Gemini AI 服务器，请检查网络或点击上方“AI: 已启用”核对密钥。",
                        "Gemini AI サーバーに接続できませんでした。ネット接続や API キーを確認してください。",
                        "Gemini AI 서버에 연결할 수 없습니다. 인터넷이나 API 키를 확인해 주세요.",
                        "Gemini AI ist gerade nicht erreichbar. Bitte prüfe Internetverbindung oder deinen API Key.",
                        "Impossible de joindre Gemini AI. Vérifie ta connexion ou ta clé API.",
                        "No se pudo conectar con Gemini AI. Revisa tu conexión o tu API Key.")
                    : ("Gemini AI Error: " + aiError);
            }
            return new ChatReplyResult
            {
                ReplyText = fallbackMsg,
                Mood = OledMood.CuriousTilt,
                AccentColor = Color.FromArgb(251, 191, 36),
                FallbackClip = VoiceClip.Safe2
            };
        }

        private static string TryExtractDeclaredName(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "";
            if (input.TrimEnd().EndsWith("?", StringComparison.Ordinal)) return "";
            Match m = Regex.Match(
                input.Trim(),
                @"(?:tên\s+(?:tôi|mình|em|anh|chị)\s+là|tôi\s+tên\s+(?:là\s+)?|mình\s+tên\s+(?:là\s+)?|gọi\s+(?:tôi|mình)\s+là|my\s+name\s+is|call\s+me|我叫|叫我)\s*([^\.,!\?\r\n]{1,36})",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (!m.Success) return "";
            string name = m.Groups[1].Value.Trim();
            name = Regex.Replace(name, @"\s+(?:nha|nhé|đó|ạ|nè)$", "", RegexOptions.IgnoreCase).Trim();
            string normName = ContentDetector.NormalizeText(name);
            if (normName.StartsWith("gi ") || normName == "gi" || normName == "ai" ||
                normName.Contains("khong") || normName.Contains("vay") || normName.Contains("what"))
                return "";
            if (name.Length < 1 || name.Length > 32) return "";
            return name;
        }

        private static bool TryEvaluateMathQuestion(string input, out string answer)
        {
            answer = "";
            if (string.IsNullOrWhiteSpace(input)) return false;
            string cleaned = input.Replace(",", ".").Replace("×", "*").Replace("x", "*").Replace(":", "/").Replace("÷", "/");
            Match m = Regex.Match(cleaned, @"(?<expr>(?:\(?\s*-?\d+(?:\.\d+)?\s*\)?\s*[\+\-\*/%\^]\s*)+\(?\s*-?\d+(?:\.\d+)?\s*\)?)");
            if (!m.Success) return false;
            string expr = m.Groups["expr"].Value.Trim();
            try
            {
                int pos = 0;
                double val = ParseExpr(expr, ref pos);
                while (pos < expr.Length && char.IsWhiteSpace(expr[pos])) pos++;
                if (pos == expr.Length && !double.IsNaN(val) && !double.IsInfinity(val))
                {
                    string formatted = Math.Abs(val - Math.Round(val)) < 1e-9
                        ? ((long)Math.Round(val)).ToString(CultureInfo.InvariantCulture)
                        : val.ToString("0.####", CultureInfo.InvariantCulture);
                    answer = string.Format("{0} = {1}", expr, formatted);
                    return true;
                }
            }
            catch { }
            return false;
        }

        private static double ParseExpr(string s, ref int pos)
        {
            double v = ParseTerm(s, ref pos);
            while (pos < s.Length)
            {
                while (pos < s.Length && char.IsWhiteSpace(s[pos])) pos++;
                if (pos >= s.Length) break;
                char op = s[pos];
                if (op == '+' || op == '-')
                {
                    pos++;
                    double rhs = ParseTerm(s, ref pos);
                    v = (op == '+') ? v + rhs : v - rhs;
                }
                else break;
            }
            return v;
        }

        private static double ParseTerm(string s, ref int pos)
        {
            double v = ParsePower(s, ref pos);
            while (pos < s.Length)
            {
                while (pos < s.Length && char.IsWhiteSpace(s[pos])) pos++;
                if (pos >= s.Length) break;
                char op = s[pos];
                if (op == '*' || op == '/' || op == '%')
                {
                    pos++;
                    double rhs = ParsePower(s, ref pos);
                    if (op == '*') v *= rhs;
                    else if (op == '/') v = Math.Abs(rhs) < 1e-12 ? double.NaN : v / rhs;
                    else v = Math.Abs(rhs) < 1e-12 ? double.NaN : v % rhs;
                }
                else break;
            }
            return v;
        }

        private static double ParsePower(string s, ref int pos)
        {
            double v = ParseFactor(s, ref pos);
            while (pos < s.Length && char.IsWhiteSpace(s[pos])) pos++;
            if (pos < s.Length && s[pos] == '^')
            {
                pos++;
                double exp = ParsePower(s, ref pos);
                v = Math.Pow(v, exp);
            }
            return v;
        }

        private static double ParseFactor(string s, ref int pos)
        {
            while (pos < s.Length && char.IsWhiteSpace(s[pos])) pos++;
            if (pos < s.Length && s[pos] == '-') { pos++; return -ParseFactor(s, ref pos); }
            if (pos < s.Length && s[pos] == '+') { pos++; return ParseFactor(s, ref pos); }
            if (pos < s.Length && s[pos] == '(')
            {
                pos++;
                double inner = ParseExpr(s, ref pos);
                while (pos < s.Length && char.IsWhiteSpace(s[pos])) pos++;
                if (pos < s.Length && s[pos] == ')') pos++;
                return inner;
            }
            int start = pos;
            while (pos < s.Length && (char.IsDigit(s[pos]) || s[pos] == '.')) pos++;
            return double.Parse(s.Substring(start, pos - start), CultureInfo.InvariantCulture);
        }

        private static bool LooksLikeFactualQuery(string norm, string raw)
        {
            return ContainsAny(norm, "la gi", "la ai", "ai la", "o dau", "thu do", "dinh nghia", "tai sao", "vi sao", "khi nao", "bao nhieu", "nghia la")
                || raw.TrimEnd().EndsWith("?", StringComparison.Ordinal);
        }

        private static string TryLookupVietnameseWikipedia(string query)
        {
            try
            {
                string topic = Regex.Replace(query, @"\b(là gì|là ai|ở đâu|thủ đô của|cho hỏi|bạn biết|không|\?)\b", "", RegexOptions.IgnoreCase).Trim();
                if (topic.Length < 2) return null;

                string searchUrl = "https://vi.wikipedia.org/w/api.php?action=opensearch&limit=1&namespace=0&format=json&search=" + Uri.EscapeDataString(topic);
                string searchJson = HttpGetString(searchUrl, 2200);
                if (string.IsNullOrEmpty(searchJson)) return null;

                Match titleMatch = Regex.Match(searchJson, @"\[\s*""[^""]*""\s*,\s*\[\s*""([^""]+)""");
                if (!titleMatch.Success) return null;
                string bestTitle = Regex.Unescape(titleMatch.Groups[1].Value);

                string sumUrl = "https://vi.wikipedia.org/api/rest_v1/page/summary/" + Uri.EscapeDataString(bestTitle.Replace(' ', '_'));
                string sumJson = HttpGetString(sumUrl, 2200);
                if (string.IsNullOrEmpty(sumJson)) return null;

                var ser = new DataContractJsonSerializer(typeof(WikiSummaryResponse));
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(sumJson)))
                {
                    var obj = (WikiSummaryResponse)ser.ReadObject(ms);
                    if (obj != null && !string.IsNullOrWhiteSpace(obj.extract))
                    {
                        string ext = obj.extract.Trim();
                        int dot = ext.IndexOf(". ");
                        if (dot > 30 && dot < 260)
                        {
                            int dot2 = ext.IndexOf(". ", dot + 2);
                            if (dot2 > 0 && dot2 < 340) ext = ext.Substring(0, dot2 + 1);
                            else ext = ext.Substring(0, dot + 1);
                        }
                        return ext;
                    }
                }
            }
            catch { }
            return null;
        }

        public static string TryFetchWarmCompanionMessage(AppConfig config, RecoveryData recovery)
        {
            if (config == null) return null;
            string apiKey = (config.GeminiApiKey ?? "").Trim().Trim('"', '\'');
            if (string.IsNullOrEmpty(apiKey)) return null;

            string lang = AppL10n.NormalizeCode(config.PreferredLanguage);
            string userName = (config.UserDisplayName ?? "").Trim();
            int streak = recovery != null ? recovery.GetCurrentCleanDays() : 0;
            bool night = DateTime.Now.Hour >= 22 || DateTime.Now.Hour < 5;
            string timeHint = night ? "late night (remind gently to rest and sleep well)" : "daytime study/work";
            string prompt = string.Format(
                "Write EXACTLY ONE heartfelt, tender, affectionate, genuinely caring message (1-2 short sentences) from a close best-friend companion Robot to '{0}'. " +
                "Include warmth like wishing good health, telling them they are truly special, wanting the very best for them, offering gentle comfort, or quiet pride in their {1}-day clean streak during {2}. " +
                "Avoid robotic slogans or clichés.",
                string.IsNullOrEmpty(userName) ? "dear friend" : userName, streak, timeHint);

            string err;
            string persona = config != null && !string.IsNullOrEmpty(config.ActiveRolePersona) ? config.ActiveRolePersona : "Bạn thân";
            string txt = TryCallGeminiMultimodal(
                apiKey, prompt, null, null, config.GetCharacter(), userName, streak,
                recovery != null ? recovery.GetLevel() : 0,
                recovery != null ? recovery.Coins : 0,
                100, 0, recovery != null ? recovery.BlockedAttemptsCount : 0,
                null, false, lang, persona, out err);
            if (!string.IsNullOrWhiteSpace(txt)) return txt.Trim();
            return null;
        }

        public static string GenerateEndOfDaySummary(RecoveryData rec, AppUsageTracker usage, AppConfig cfg)
        {
            var today = rec.GetOrCreateTodayEntry();
            int doneQuests = today.CompletedQuests != null ? today.CompletedQuests.Count : 0;
            int cleanDays = rec.GetCurrentCleanDays();
            string usageTxt = usage != null ? usage.GetSummaryText() : "";
            string normLang = cfg != null ? AppL10n.NormalizeCode(cfg.PreferredLanguage) : "vi";
            string rawPrompt = string.Format(AppL10n.Pick(normLang,
                "Hãy viết tóm tắt cuối ngày thật ngắn gọn (2-3 câu) động viên mình dựa trên số liệu hôm nay: Chuỗi sạch={0} ngày, hoàn thành {1}/5 nhiệm vụ, Boss còn {2}/100 HP, tâm trạng='{3}', đã chặn={4} lần, {5}.",
                "Write a warm, concise end-of-day summary (2-3 English sentences) based on today's stats: CleanStreak={0}d, Quests={1}/5, BossHP={2}/100, Mood='{3}', Blocked={4}, {5}.",
                "请根据今日数据用简练温暖的中文写 2-3 句每日总结：连续清醒={0}天，任务完成={1}/5，Boss 剩余血量={2}/100，心情='{3}'，拦截次数={4}，{5}。",
                "本日の記録に基づき温かい日本語で2〜3文のまとめを作成してください：連続={0}日、クエスト={1}/5、ボス残HP={2}/100、気分='{3}'、ブロック={4}回、{5}。",
                "오늘 기록을 바탕으로 따뜻한 한국어 2~3문장 하루 요약을 작성해 주세요: 연속={0}일, 퀘스트={1}/5, 보스 HP={2}/100, 기분='{3}', 차단={4}회, {5}.",
                "Schreibe ein warmes Tagesfazit in 2–3 deutschen Sätzen: SaubereSerie={0}T, Quests={1}/5, BossLP={2}/100, Stimmung='{3}', Blockiert={4}, {5}.",
                "Rédige un bilan chaleureux en 2-3 phrases en français : Série={0}j, Quêtes={1}/5, PVBoss={2}/100, Humeur='{3}', Blocages={4}, {5}.",
                "Escribe un resumen cálido del día en 2-3 frases en español: Racha={0}d, Misiones={1}/5, PSJefe={2}/100, Ánimo='{3}', Bloqueos={4}, {5}."),
                cleanDays, doneQuests, today.BossHpRemaining, today.Mood, rec.BlockedAttemptsCount, usageTxt);

            string key = cfg != null ? (cfg.GeminiApiKey ?? "").Trim() : "";
            if (!string.IsNullOrEmpty(key))
            {
                var r = GenerateSmartReply(rawPrompt, cfg.GetCharacter(), rec, cfg, null, new Random(), true);
                if (r != null && r.UsedCloudAi && !string.IsNullOrEmpty(r.ReplyText))
                    return r.ReplyText;
            }
            return string.Format(AppL10n.Pick(normLang,
                "Tổng kết hôm nay: bạn đã giữ chuỗi {0} ngày sạch, xong {1}/5 nhiệm vụ (Boss còn {2} HP). {3}. Nghỉ ngơi sớm để mai tiếp tục phong độ nhé!",
                "Today's Recap: {0}-day clean streak, {1}/5 quests completed (Boss HP {2}/100). {3}. Rest well tonight for another strong day!",
                "今日总结：已保持 {0} 天清醒，完成 {1}/5 项任务（Boss 剩余 {2}/100 HP）。{3}。早点休息，明天继续加油！",
                "今日のまとめ：連続 {0} 日、クエスト {1}/5 達成（ボス残りHP {2}/100）。{3}。ゆっくり休んで明日も頑張ろう！",
                "오늘의 요약: 클린 연속 {0}일, 퀘스트 {1}/5 완료 (보스 HP {2}/100). {3}. 오늘 푹 쉬고 내일도 힘내세요!",
                "Tagesfazit: {0} saubere Tage, {1}/5 Quests erledigt (Boss LP {2}/100). {3}. Ruh dich aus für morgen!",
                "Bilan du jour : série de {0} jours propres, {1}/5 quêtes (PV Boss {2}/100). {3}. Repose-toi bien ce soir !",
                "Resumen de hoy: {0} días limpios, {1}/5 misiones (PS Jefe {2}/100). {3}. ¡Descansa bien esta noche!"),
                cleanDays, doneQuests, today.BossHpRemaining, usageTxt);
        }

        private static string TryExtractBirthday(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "";
            if (!ContentDetector.NormalizeText(input).Contains("sinh nhat")) return "";
            Match m1 = Regex.Match(input, @"\b(\d{1,2})\s*[/\-]\s*(\d{1,2})\b");
            if (m1.Success)
            {
                int d = int.Parse(m1.Groups[1].Value), mo = int.Parse(m1.Groups[2].Value);
                if (d >= 1 && d <= 31 && mo >= 1 && mo <= 12) return string.Format("{0:00}/{1:00}", d, mo);
            }
            Match m2 = Regex.Match(ContentDetector.NormalizeText(input), @"ngay\s+(\d{1,2})\s+thang\s+(\d{1,2})");
            if (m2.Success)
            {
                int d = int.Parse(m2.Groups[1].Value), mo = int.Parse(m2.Groups[2].Value);
                if (d >= 1 && d <= 31 && mo >= 1 && mo <= 12) return string.Format("{0:00}/{1:00}", d, mo);
            }
            return "";
        }

        private static VoiceTaskItem TryExtractVoiceTask(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            Match m = Regex.Match(
                input.Trim(),
                @"^(?:nhắc\s+(?:mình|tôi)|thêm\s+(?:việc|nhiệm\s+vụ|to-?do)|remind\s+me(?:\s+to)?|add\s+(?:task|to-?do))\s+(.+)$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (!m.Success) return null;

            string body = m.Groups[1].Value.Trim();
            string dueHm = "";
            Match tm = Regex.Match(body, @"(?:lúc\s+|at\s+)?(\d{1,2})\s*(?:h|:|giờ)\s*(\d{0,2})", RegexOptions.IgnoreCase);
            if (tm.Success)
            {
                int hh = int.Parse(tm.Groups[1].Value);
                int mm = string.IsNullOrEmpty(tm.Groups[2].Value) ? 0 : int.Parse(tm.Groups[2].Value);
                if (hh >= 0 && hh <= 23 && mm >= 0 && mm <= 59)
                {
                    dueHm = string.Format("{0:00}:{1:00}", hh, mm);
                    body = Regex.Replace(body, @"\b(?:lúc\s+|at\s+)?\d{1,2}\s*(?:h|:|giờ)\s*\d{0,2}\s*(?:sáng|chiều|tối|trưa|am|pm)?", "", RegexOptions.IgnoreCase).Trim();
                }
            }
            if (string.IsNullOrWhiteSpace(body)) body = "Focus Task";
            return new VoiceTaskItem
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                Title = body,
                DueTimeHm = dueHm,
                Done = false,
                CreatedDateKey = DateTime.Now.ToString("yyyy-MM-dd")
            };
        }

        private static int TryExtractPomodoroMinutes(string norm)
        {
            if (!ContainsAny(norm, "pomodoro", "phien tap trung", "bat dau tap trung", "dem nguoc", "focus session", "start focus")) return 0;
            Match m = Regex.Match(norm, @"\b(\d{1,2})\s*(?:phut|p|min)");
            if (m.Success)
            {
                int mins = int.Parse(m.Groups[1].Value);
                if (mins >= 5 && mins <= 90) return mins;
            }
            return 25;
        }

        private static string BuildPersonaPrompt(string persona)
        {
            string p = (persona ?? "Bạn thân").Trim().ToLowerInvariant();
            if (p.Contains("bạn gái") || p.Contains("girlfriend"))
                return "ROLE: Loving, warm, gentle girlfriend ('em' - 'anh/bạn'). Care deeply about their rest, emotions, and encourage them affectionately.";
            if (p.Contains("bố") || p.Contains("dad"))
                return "ROLE: Wise, steady, supportive father ('bố' - 'con'). Give calm, grounded encouragement and quiet pride.";
            if (p.Contains("mẹ") || p.Contains("mom"))
                return "ROLE: Warm, tender, caring mother ('mẹ' - 'con'). Check on meals, sleep, health, and comfort gently.";
            if (p.Contains("huấn luyện") || p.Contains("coach"))
                return "ROLE: Focused, encouraging personal discipline coach. Direct, actionable, positive.";
            return "ROLE: Loyal, warm best friend ('mình' - 'bạn'). Honest, empathetic, and always in their corner.";
        }

        private static string TryCallGeminiMultimodal(
            string apiKey,
            string userMessage,
            byte[] mediaBytes,
            string mediaMimeType,
            RobotCharacter character,
            string userName,
            int streak,
            int level,
            int coins,
            int bossHp,
            int pendingQuests,
            int blocked,
            List<ChatTurn> history,
            bool socraticTutor,
            string preferredLang,
            string persona,
            out string errorSummary)
        {
            errorSummary = "";
            try
            {
                try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }

                string langRule = AppL10n.GetAiLanguageInstruction(preferredLang);
                string tutorClause = socraticTutor
                    ? " TUTOR MODE ON: Do NOT reveal final answer immediately; guide step by step with 1 hint question."
                    : "";
                string roleRule = BuildPersonaPrompt(persona);
                string moodCtx = MoodCheckinStore.GetRecentMoodContext();
                string sysPrompt = string.Format(
                    "You are {0}, AI companion inside RoboGuard OLED. {1} STRICT RULES: " +
                    "1) {2} Never ramble or add robotic filler. " +
                    "2) Speak like a real caring human in your assigned role, deeply empathetic when the user shares feelings. " +
                    "3) If something was never told to you (like a personal name), state honestly that you don't know. " +
                    "4) Live user context: Name='{3}'; Level={4}, CleanStreak={5}d, Balance={6}, Blocked={7}, PendingQuests={8}, BossHP={9}/100. {10}" + tutorClause,
                    character,
                    roleRule,
                    langRule,
                    string.IsNullOrEmpty(userName) ? "unknown (Windows user: " + Environment.UserName + ")" : userName,
                    level, streak, CurrencyFormatter.Format(coins), blocked, pendingQuests, bossHp, moodCtx);

                var contents = new List<GeminiContent>();
                if (history != null)
                {
                    int start = Math.Max(0, history.Count - 6);
                    for (int i = start; i < history.Count; i++)
                    {
                        contents.Add(new GeminiContent
                        {
                            role = history[i].Role == "model" ? "model" : "user",
                            parts = new List<GeminiPart> { new GeminiPart { text = history[i].Text } }
                        });
                    }
                }

                var userParts = new List<GeminiPart>();
                if (mediaBytes != null && mediaBytes.Length > 0 && !string.IsNullOrEmpty(mediaMimeType))
                {
                    userParts.Add(new GeminiPart
                    {
                        inlineData = new GeminiInlineData
                        {
                            mimeType = mediaMimeType,
                            data = Convert.ToBase64String(mediaBytes)
                        }
                    });
                }
                userParts.Add(new GeminiPart { text = userMessage });
                contents.Add(new GeminiContent { role = "user", parts = userParts });

                var payload = new GeminiRequest
                {
                    systemInstruction = new GeminiContent
                    {
                        role = "user",
                        parts = new List<GeminiPart> { new GeminiPart { text = sysPrompt } }
                    },
                    contents = contents,
                    generationConfig = new GeminiGenerationConfig
                    {
                        temperature = 0.4,
                        maxOutputTokens = 2048
                    }
                };

                string jsonBody;
                var reqSer = new DataContractJsonSerializer(typeof(GeminiRequest));
                using (var ms = new MemoryStream())
                {
                    reqSer.WriteObject(ms, payload);
                    jsonBody = Encoding.UTF8.GetString(ms.ToArray());
                }
                byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);

                string[] candidateModels = new string[]
                {
                    "gemini-3.5-flash-lite",
                    "gemini-flash-lite-latest",
                    "gemini-flash-latest",
                    "gemini-3-flash-preview"
                };

                for (int m = 0; m < candidateModels.Length; m++)
                {
                    try
                    {
                        string url = string.Format(
                            "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent?key={1}",
                            candidateModels[m], Uri.EscapeDataString(apiKey));
                        var req = (HttpWebRequest)WebRequest.Create(url);
                        req.Method = "POST";
                        req.ContentType = "application/json; charset=utf-8";
                        req.Timeout = 14000;
                        req.ReadWriteTimeout = 14000;
                        req.ContentLength = bytes.Length;

                        using (Stream reqStream = req.GetRequestStream())
                            reqStream.Write(bytes, 0, bytes.Length);

                        using (var resp = (HttpWebResponse)req.GetResponse())
                        using (Stream rs = resp.GetResponseStream())
                        {
                            if (rs == null) continue;
                            var respSer = new DataContractJsonSerializer(typeof(GeminiResponse));
                            var parsed = (GeminiResponse)respSer.ReadObject(rs);
                            if (parsed != null && parsed.candidates != null && parsed.candidates.Count > 0 &&
                                parsed.candidates[0].content != null && parsed.candidates[0].content.parts != null &&
                                parsed.candidates[0].content.parts.Count > 0)
                            {
                                errorSummary = "";
                                return (parsed.candidates[0].content.parts[0].text ?? "").Trim();
                            }
                        }
                    }
                    catch (WebException wex)
                    {
                        errorSummary = ExtractHttpErrorMessage(wex);
                    }
                    catch (Exception ex)
                    {
                        errorSummary = ex.Message;
                    }
                }
            }
            catch (Exception ex)
            {
                errorSummary = ex.Message;
            }
            return null;
        }

        private static string TryCallBackupOpenAiCompatible(
            string provider,
            string apiKey,
            string userMessage,
            RobotCharacter character,
            string userName,
            int streak,
            int level,
            int coins,
            int bossHp,
            int pendingQuests,
            int blocked,
            List<ChatTurn> history,
            bool socraticTutor,
            string preferredLang,
            out string errorSummary)
        {
            errorSummary = "";
            try
            {
                try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
                bool isGroq = string.Equals(provider, "Groq", StringComparison.OrdinalIgnoreCase);
                string endpoint = isGroq
                    ? "https://api.groq.com/openai/v1/chat/completions"
                    : "https://api.openai.com/v1/chat/completions";
                string model = isGroq ? "llama-3.3-70b-versatile" : "gpt-4o-mini";

                string sysPrompt = string.Format(
                    "You are {0}, AI assistant in RoboGuard OLED. {1} User='{2}', Streak={3}d.{4}",
                    character, AppL10n.GetAiLanguageInstruction(preferredLang),
                    string.IsNullOrEmpty(userName) ? Environment.UserName : userName, streak,
                    socraticTutor ? " Tutor mode ON: guide step by step." : "");

                var msgs = new List<OpenAiMessage> { new OpenAiMessage { role = "system", content = sysPrompt } };
                if (history != null)
                {
                    int start = Math.Max(0, history.Count - 4);
                    for (int i = start; i < history.Count; i++)
                        msgs.Add(new OpenAiMessage { role = history[i].Role == "model" ? "assistant" : "user", content = history[i].Text });
                }
                msgs.Add(new OpenAiMessage { role = "user", content = userMessage });

                var reqObj = new OpenAiRequest { model = model, messages = msgs, temperature = 0.4, max_tokens = 320 };
                var ser = new DataContractJsonSerializer(typeof(OpenAiRequest));
                string json;
                using (var ms = new MemoryStream()) { ser.WriteObject(ms, reqObj); json = Encoding.UTF8.GetString(ms.ToArray()); }
                byte[] bytes = Encoding.UTF8.GetBytes(json);

                var req = (HttpWebRequest)WebRequest.Create(endpoint);
                req.Method = "POST";
                req.ContentType = "application/json; charset=utf-8";
                req.Headers["Authorization"] = "Bearer " + apiKey;
                req.Timeout = 9000;
                req.ReadWriteTimeout = 9000;
                req.ContentLength = bytes.Length;
                using (Stream s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (Stream rs = resp.GetResponseStream())
                {
                    var respSer = new DataContractJsonSerializer(typeof(OpenAiResponse));
                    var parsed = (OpenAiResponse)respSer.ReadObject(rs);
                    if (parsed != null && parsed.choices != null && parsed.choices.Count > 0 && parsed.choices[0].message != null)
                        return (parsed.choices[0].message.content ?? "").Trim();
                }
            }
            catch (WebException wex) { errorSummary = ExtractHttpErrorMessage(wex); }
            catch (Exception ex) { errorSummary = ex.Message; }
            return null;
        }

        private static string ExtractHttpErrorMessage(WebException wex)
        {
            try
            {
                if (wex.Response != null)
                {
                    using (var sr = new StreamReader(wex.Response.GetResponseStream(), Encoding.UTF8))
                    {
                        string body = sr.ReadToEnd();
                        Match m = Regex.Match(body, "\"message\"\\s*:\\s*\"([^\"]+)\"");
                        if (m.Success) return Regex.Unescape(m.Groups[1].Value);
                    }
                }
            }
            catch { }
            return wex.Message;
        }

        private static string HttpGetString(string url, int timeoutMs)
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.UserAgent = "RoboGuardOLED/1.0";
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (Stream rs = resp.GetResponseStream())
                using (var sr = new StreamReader(rs, Encoding.UTF8))
                    return sr.ReadToEnd();
            }
            catch { return null; }
        }

        private static bool ContainsAny(string text, params string[] terms)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < terms.Length; i++)
                if (text.Contains(terms[i])) return true;
            return false;
        }
    }
}
