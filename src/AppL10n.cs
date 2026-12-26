using System;
using System.Collections.Generic;

namespace RoboGuardOLED
{
    public static class AppL10n
    {
        public static readonly string[] SupportedCodes = new string[] { "vi", "en", "zh", "ja", "ko", "de", "fr", "es" };

        public static string NormalizeCode(string code)
        {
            string c = (code ?? "").Trim().ToLowerInvariant();
            if (c.StartsWith("en")) return "en";
            if (c.StartsWith("ja") || c == "jp") return "ja";
            if (c.StartsWith("ko") || c == "kr") return "ko";
            if (c.StartsWith("zh") || c == "cn") return "zh";
            if (c.StartsWith("de")) return "de";
            if (c.StartsWith("fr")) return "fr";
            if (c.StartsWith("es")) return "es";
            return "vi";
        }

        public static string GetLanguageDisplayName(string code)
        {
            switch (NormalizeCode(code))
            {
                case "en": return "English (US/UK)";
                case "zh": return "中文 (Mandarin)";
                case "ja": return "日本語 (Japanese)";
                case "ko": return "한국어 (Korean)";
                case "de": return "Deutsch (German)";
                case "fr": return "Français (French)";
                case "es": return "Español (Spanish)";
                default: return "Tiếng Việt (Hoài My)";
            }
        }

        public static string GetShortCode(string code)
        {
            switch (NormalizeCode(code))
            {
                case "en": return "EN";
                case "zh": return "中文";
                case "ja": return "JP";
                case "ko": return "KR";
                case "de": return "DE";
                case "fr": return "FR";
                case "es": return "ES";
                default: return "VI";
            }
        }

        public static string Pick(string lang, string vi, string en, string zh, string ja, string ko, string de, string fr, string es)
        {
            switch (NormalizeCode(lang))
            {
                case "en": return en;
                case "zh": return zh;
                case "ja": return ja;
                case "ko": return ko;
                case "de": return de;
                case "fr": return fr;
                case "es": return es;
                default: return vi;
            }
        }

        public static string GetAiLanguageInstruction(string code)
        {
            switch (NormalizeCode(code))
            {
                case "en": return "Respond in clear, concise natural English (1-4 sentences, straight to the point). MANDATORY: Immediately after each sentence (or at the end of each short reply), ALWAYS include the exact natural Vietnamese translation inside parentheses (...), e.g. 'Stay focused! (Hãy giữ tập trung nhé!)'";
                case "ja": return "簡潔で自然な日本語で1〜4文で要点だけを回答してください。必須：各文の直後に必ず自然なベトナム語訳を括弧 (...) で付けてください。例：「こんにちは！(Xin chào!)」";
                case "ko": return "자연스럽고 간결한 한국어로 1~4문장 이내로 핵심만 답변하세요. 필수: 각 문장 바로 뒤에 자연스러운 베트남어 번역을 괄호 (...) 안에 반드시 넣으세요. 예: '안녕하세요! (Xin chào!)'";
                case "zh": return "请用简洁自然的中文在1-4句内直奔主题回答。必须要求：每句话后面都必须紧跟括号 (...) 标注准确的越南语翻译，例如：'你好！(Xin chào!)'";
                case "de": return "Antworte in klarem, prägnantem Deutsch (1–4 Sätze, direkt auf den Punkt). PFLICHT: Füge nach jedem Satz sofort die genaue vietnamesische Übersetzung in Klammern (...) hinzu, z. B. 'Hallo! (Xin chào!)'";
                case "fr": return "Réponds en français clair et concis (1 à 4 phrases, va droit au but). OBLIGATOIRE : Ajoute immédiatement après chaque phrase sa traduction vietnamienne exacte entre parenthèses (...), ex. 'Bonjour ! (Xin chào !)'";
                case "es": return "Responde en español claro y conciso (1 a 4 frases, directo al grano). OBLIGATORIO: Después de cada frase incluye siempre la traducción exacta al vietnamita entre paréntesis (...), p. ej. '¡Hola! (Xin chào!)'";
                default: return "Trả lời bằng tiếng Việt chính xác, đi THẲNG vào trọng tâm câu hỏi trong 1-4 câu ngắn, KHÔNG vòng vo.";
            }
        }

        public static string GetPostureAnalysisPrompt(string code)
        {
            switch (NormalizeCode(code))
            {
                case "en":
                    return "Analyze my sitting/study posture, eye distance from the laptop screen, head/neck angle, and lighting in this webcam photo. Give a quick score (/10) and 2-3 clear ergonomic tips to improve immediately.";
                case "ja":
                    return "このカメラ写真から私の学習姿勢（背筋・首の角度・画面との距離・照明の明るさ）を評価し、10点満点のスコアと今すぐ直せるポイントを2〜3点簡潔に教えてください。";
                case "ko":
                    return "이 웹캠 사진에서 내 공부 자세(허리/목 각도, 화면 거리, 조명 밝기)를 분석해서 10점 만점 점수와 바로 고칠 수 있는 2~3가지 팁을 알려주세요.";
                case "zh":
                    return "请根据这张摄像头照片分析我的学习坐姿（腰背与颈部角度、眼睛与屏幕距离、光线亮度），给出10分制评分和2-3条立即可改的建议。";
                case "de":
                    return "Bewerte meine Sitz- und Lernhaltung, den Abstand zum Bildschirm, den Nackenwinkel und die Beleuchtung auf diesem Webcam-Foto. Gib eine kurze Bewertung (/10) und 2–3 konkrete Tipps.";
                case "fr":
                    return "Analyse ma posture assise/d'étude, la distance des yeux à l'écran, l'angle du cou et l'éclairage sur cette photo webcam. Donne une note (/10) et 2 à 3 conseils rapides.";
                case "es":
                    return "Analiza mi postura al sentarme/estudiar, la distancia de los ojos a la pantalla, el ángulo del cuello y la iluminación en esta foto. Dame una nota (/10) y 2-3 consejos claros.";
                default:
                    return "Hãy quan sát ảnh webcam này và nhận xét tư thế ngồi học/làm việc của mình (lưng, cổ, khoảng cách tới màn hình laptop, ánh sáng). Chấm điểm /10 và đưa ra 2-3 gợi ý chỉnh tư thế ngay cho đỡ mỏi nhé.";
            }
        }

        public static string GetExternalTutorTextPrompt(string code, string selectedText, bool socratic)
        {
            string l = NormalizeCode(code);
            if (l == "en")
                return socratic
                    ? "I highlighted this while studying outside the app. Explain the core concept clearly first, then give me 1 guiding question so I think through it:\n\n" + selectedText
                    : "I highlighted this while studying/reading. Explain clearly, concisely, and give a quick takeaway or fix if it's code/error:\n\n" + selectedText;
            if (l == "ja")
                return socratic
                    ? "学習中に選択した内容です。核心をわかりやすく解説し、理解を深めるための誘導質問を1つ出してください:\n\n" + selectedText
                    : "学習/読書中に選択した内容です。要点をわかりやすく解説し（コード/エラーなら原因と修正案も）、簡潔に教えてください:\n\n" + selectedText;
            if (l == "ko")
                return socratic
                    ? "학습 중 선택한 내용입니다. 핵심 개념을 먼저 쉽게 설명하고 스스로 생각해 볼 힌트 질문을 1개 해 주세요:\n\n" + selectedText
                    : "학습/독서 중 선택한 내용입니다. 핵심을 명확하고 간결하게 설명해 주세요(코드/오류면 원인과 해결법 포함):\n\n" + selectedText;
            if (l == "zh")
                return socratic
                    ? "这是我在学习时划选的内容。请先简明解释核心概念，再提出1个引导思考的问题：\n\n" + selectedText
                    : "这是我在阅读/学习时划选的内容。请直奔主题简明解释重点（若为代码或报错请说明原因与改法）：\n\n" + selectedText;
            if (l == "de")
                return socratic
                    ? "Diesen Textausschnitt habe ich markiert. Erkläre den Kernpunkt klar und stelle mir dann 1 Leitfrage zum Mitdenken:\n\n" + selectedText
                    : "Diesen Text/Code habe ich beim Lernen markiert. Erkläre ihn klar, prägnant und nenne ggf. die Lösung:\n\n" + selectedText;
            if (l == "fr")
                return socratic
                    ? "J'ai surligné ce passage en étudiant. Explique l'essentiel clairement puis pose-moi 1 question pour me guider :\n\n" + selectedText
                    : "J'ai surligné ce passage/code en lisant. Explique-le clairement et brièvement (avec correction si erreur) :\n\n" + selectedText;
            if (l == "es")
                return socratic
                    ? "Resalté esto mientras estudiaba. Explica el concepto clave primero y luego hazme 1 pregunta guía:\n\n" + selectedText
                    : "Resalté este texto/código mientras leía. Explícalo de forma clara y concisa:\n\n" + selectedText;
            return socratic
                ? "Mình đang đọc tài liệu bên ngoài và bôi đen phần này. Hãy đóng vai Gia sư: giải thích ngắn gọn bản chất cốt lõi trước, sau đó đặt 1 câu hỏi gợi mở để mình tự suy nghĩ:\n\n" + selectedText
                : "Mình đang đọc tài liệu bên ngoài và bôi đen phần này. Hãy giải thích thật dễ hiểu, đi thẳng vào trọng tâm (nếu là công thức/tiếng Anh/code lỗi thì giải nghĩa và chỉ cách áp dụng/sửa):\n\n" + selectedText;
        }

        public static string GetExternalTutorImagePrompt(string code, bool socratic)
        {
            string l = NormalizeCode(code);
            if (l == "en")
                return socratic
                    ? "I snipped this region from a document I'm reading. As my Tutor, explain what it means step by step and give 1 guiding hint rather than spoiling everything at once."
                    : "I snipped this region from a document/screen I'm reading. Read any text/equations/code inside carefully and explain it clearly and concisely.";
            if (l == "ja")
                return socratic
                    ? "読んでいる資料から切り取った画像です。家庭教師として要点を段階的に説明し、自分で考えるヒントを1つ出してください。"
                    : "読んでいる資料・画面から切り取った画像です。中の文字・数式・コードを正確に読み取り、わかりやすく簡潔に解説してください。";
            if (l == "ko")
                return socratic
                    ? "읽고 있던 문서에서 캡처한 영역입니다. 튜터로서 단계별 핵심을 설명하고 스스로 풀 수 있는 힌트를 1개 주세요."
                    : "읽고 있던 문서/화면에서 캡처한 이미지입니다. 텍스트, 수식, 코드를 정확히 읽고 명확하게 설명해 주세요.";
            if (l == "zh")
                return socratic
                    ? "这是我从正在阅读的文档中截取的区域。请作为导师分步讲解要点，并给1个思考提示。"
                    : "这是我从正在阅读的文档/屏幕中截取的区域。请准确识别其中的文字、公式或代码，简明扼要地讲解清楚。";
            if (l == "de")
                return socratic
                    ? "Ich habe diesen Bildausschnitt aus einem Dokument erstellt. Erkläre Schritt für Schritt den Kern und gib mir 1 Denkanstoß."
                    : "Ich habe diesen Bildausschnitt erfasst. Lies Text, Formeln oder Code genau und erkläre es kurz und verständlich.";
            if (l == "fr")
                return socratic
                    ? "J'ai capturé cette zone d'un document. En tant que tuteur, explique étape par étape avec 1 indice pour me guider."
                    : "J'ai capturé cette zone à l'écran. Lis le texte, les formules ou le code et explique clairement et brièvement.";
            if (l == "es")
                return socratic
                    ? "Capturé esta zona de un documento. Como tutor, explícame paso a paso la idea y dame 1 pista guía."
                    : "Capturé esta parte de la pantalla. Lee el texto, fórmulas o código y explícame claramente en resumen.";
            return socratic
                ? "Mình vừa chụp khoanh vùng phần đang đọc từ tài liệu ngoài app. Hãy đóng vai Gia sư: đọc kỹ nội dung/công thức/lỗi trong ảnh, tóm tắt bản chất và gợi ý từng bước để mình tự hiểu!"
                : "Mình vừa chụp khoanh vùng phần đang đọc từ tài liệu ngoài app. Hãy đọc kỹ chữ/công thức/biểu đồ/code lỗi trong ảnh và giải thích thật rõ ràng, dễ hiểu!";
        }

        public static string GetFocusSoundLabel(string code, FocusSoundKind kind)
        {
            string l = NormalizeCode(code);
            if (l == "en")
            {
                if (l == "de")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Sanfter Regen";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Akustikgitarre";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Gitarre & Regen";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Warmes Piano";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Melodisches Piano";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Midnight Chillhop";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Deep Study Beats";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Aus";
                }
            }
            if (l == "fr")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Pluie Douce";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitare Acoustique";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitare & Pluie";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Chaleureux";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Mélodique";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Nocturne";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Étude";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Désactivé";
                }
            }
            if (l == "es")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Lluvia Suave";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitarra Acústica";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitarra y Lluvia";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Cálido";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Melódico";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Nocturno";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Estudio";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Apagado";
                }
            }
            switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Soft Light Rain";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Acoustic Guitar";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitar & Light Rain";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Warm Rhodes Piano";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Melodic Piano";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Midnight Chillhop";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Deep Study Beats";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Cafe Jazz";
                    default: return "Off (Silent)";
                }
            }
            if (l == "ja")
            {
                if (l == "de")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Sanfter Regen";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Akustikgitarre";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Gitarre & Regen";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Warmes Piano";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Melodisches Piano";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Midnight Chillhop";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Deep Study Beats";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Aus";
                }
            }
            if (l == "fr")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Pluie Douce";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitare Acoustique";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitare & Pluie";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Chaleureux";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Mélodique";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Nocturne";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Étude";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Désactivé";
                }
            }
            if (l == "es")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Lluvia Suave";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitarra Acústica";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitarra y Lluvia";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Cálido";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Melódico";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Nocturno";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Estudio";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Apagado";
                }
            }
            switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. 雨音と焚き火";
                    case FocusSoundKind.BrownNoise: return "2. ブラウンノイズ";
                    case FocusSoundKind.AlphaWave: return "3. アルファ波 10Hz";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi ピアノ和音";
                    case FocusSoundKind.ForestStream: return "5. 森の小川と風鈴";
                    case FocusSoundKind.CyberChill: return "6. チル・スペース曲";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi スタディビート";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi 深夜ジャズ";
                    default: return "オフ (消音)";
                }
            }
            if (l == "ko")
            {
                if (l == "de")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Sanfter Regen";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Akustikgitarre";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Gitarre & Regen";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Warmes Piano";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Melodisches Piano";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Midnight Chillhop";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Deep Study Beats";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Aus";
                }
            }
            if (l == "fr")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Pluie Douce";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitare Acoustique";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitare & Pluie";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Chaleureux";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Mélodique";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Nocturne";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Étude";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Désactivé";
                }
            }
            if (l == "es")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Lluvia Suave";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitarra Acústica";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitarra y Lluvia";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Cálido";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Melódico";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Nocturno";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Estudio";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Apagado";
                }
            }
            switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. 빗소리와 모닥불";
                    case FocusSoundKind.BrownNoise: return "2. 딥 브라운 노이즈";
                    case FocusSoundKind.AlphaWave: return "3. 알파파 10Hz";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi 피아노 화음";
                    case FocusSoundKind.ForestStream: return "5. 숲속 시냇물과 풍경";
                    case FocusSoundKind.CyberChill: return "6. 칠 스페이스 신스";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi 스터디 비트";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi 미드나잇 재즈";
                    default: return "끄기";
                }
            }
            if (l == "zh")
            {
                if (l == "de")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Sanfter Regen";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Akustikgitarre";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Gitarre & Regen";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Warmes Piano";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Melodisches Piano";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Midnight Chillhop";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Deep Study Beats";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Aus";
                }
            }
            if (l == "fr")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Pluie Douce";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitare Acoustique";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitare & Pluie";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Chaleureux";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Mélodique";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Nocturne";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Étude";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Désactivé";
                }
            }
            if (l == "es")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Lluvia Suave";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitarra Acústica";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitarra y Lluvia";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Cálido";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Melódico";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Nocturno";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Estudio";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Apagado";
                }
            }
            switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. 细雨与暖炉";
                    case FocusSoundKind.BrownNoise: return "2. 深度棕噪音";
                    case FocusSoundKind.AlphaWave: return "3. 阿尔法脑波 10Hz";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi 温暖电钢";
                    case FocusSoundKind.ForestStream: return "5. 林间溪流风铃";
                    case FocusSoundKind.CyberChill: return "6. 太空冥想旋律";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi 轻节拍学习";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi 午夜爵士";
                    default: return "关闭音乐";
                }
            }
            if (l == "de")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Sanfter Regen";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Akustikgitarre";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Gitarre & Regen";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Warmes Piano";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Melodisches Piano";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Midnight Chillhop";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Deep Study Beats";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Aus";
                }
            }
            if (l == "fr")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Pluie Douce";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitare Acoustique";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitare & Pluie";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Chaleureux";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Mélodique";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Nocturne";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Étude";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Désactivé";
                }
            }
            if (l == "es")
            {
                switch (kind)
                {
                    case FocusSoundKind.SoftRain: return "1. Lo-Fi Lluvia Suave";
                    case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitarra Acústica";
                    case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitarra y Lluvia";
                    case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Cálido";
                    case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Melódico";
                    case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Nocturno";
                    case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Estudio";
                    case FocusSoundKind.LoFiNight: return "8. Lo-Fi Café Jazz";
                    default: return "Apagado";
                }
            }
            switch (kind)
            {
                case FocusSoundKind.SoftRain: return "1. Lo-Fi Mưa Nhẹ & Pad Ấm";
                case FocusSoundKind.BrownNoise: return "2. Lo-Fi Guitar Acoustic";
                case FocusSoundKind.AlphaWave: return "3. Lo-Fi Guitar & Mưa Nhẹ";
                case FocusSoundKind.LoFiRhodes: return "4. Lo-Fi Piano Ấm Áp";
                case FocusSoundKind.ForestStream: return "5. Lo-Fi Piano Giai Điệu";
                case FocusSoundKind.CyberChill: return "6. Lo-Fi Chillhop Đêm Khuya";
                case FocusSoundKind.LoFiStudy: return "7. Lo-Fi Beats Học Tập";
                case FocusSoundKind.LoFiNight: return "8. Lo-Fi Jazz Quán Cà Phê";
                default: return "Tắt nhạc";
            }
        }

        public static string GetLocalizedVoiceClipText(string code, VoiceClip clip)
        {
            string l = NormalizeCode(code);
            if (l == "en")
            {
                switch (clip)
                {
                    case VoiceClip.Welcome: return "Hello! I am RoboGuard OLED. Let's stay focused together!";
                    case VoiceClip.TestVoice: return "English voice is working loud and clear!";
                    case VoiceClip.Paused: return "I am resting briefly. Tap to resume protection anytime.";
                    case VoiceClip.Resumed: return "Protection and companion voice are active again!";
                    case VoiceClip.AuraHi: return "Hi, I am Aura! Let's build a calm and productive day.";
                    case VoiceClip.TitanHi: return "Titan online! Stay sharp, stay disciplined!";
                    case VoiceClip.MochiHi: return "Hey there, I'm Mochi! Ready to crush your goals today?";
                    case VoiceClip.ZenHi: return "Zen is here with you. Breathe steady and focus deeply.";
                    case VoiceClip.Safe1: return "All settings saved! Everything looks clean and safe.";
                    case VoiceClip.Safe2: return "Deep breath — calm mind makes every task effortless.";
                    case VoiceClip.Morning: return "Good morning! Start strong and guard your focus today.";
                    case VoiceClip.NightCare: return "It is getting late! Rest well so tomorrow is stronger.";
                    case VoiceClip.CheckinOk: return "Awesome discipline! Streak updated.";
                    case VoiceClip.QuestDone: return "Great job! Quest completed and Boss took heavy damage!";
                    case VoiceClip.GameWin: return "Victory! Your focus speed is impressive.";
                    case VoiceClip.StreakUp: return "Clean streak leveled up! Keep protecting your progress.";
                    case VoiceClip.SosStart: return "Pause right now! Look at cute pets or breathe for 42 seconds.";
                    case VoiceClip.SosBreathe: return "Inhale slow, hold gently, exhale stress. You are in control.";
                    case VoiceClip.SosVictory: return "You overcame the urge and defeated today's Boss!";
                    case VoiceClip.AlertBlock:
                    case VoiceClip.AlertImage: return "Warning! Sensitive content detected. Closing immediately!";
                    case VoiceClip.SlipKind: return "Don't worry. Stand up again, learn the trigger, and continue.";
                    case VoiceClip.ExitPlea: return "Wait! Please think carefully during this cooldown before leaving.";
                    default: return "Stay focused! Long-term peace beats short-term distraction.";
                }
            }
            if (l == "ja")
            {
                switch (clip)
                {
                    case VoiceClip.Welcome: return "こんにちは！ロボガードOLEDです。今日も一緒に集中しましょう！";
                    case VoiceClip.TestVoice: return "日本語の音声テスト、クリアに聞こえています！";
                    case VoiceClip.Resumed: return "ロボットの音声と保護機能を再開しました！";
                    case VoiceClip.AlertBlock:
                    case VoiceClip.AlertImage: return "警告！不適切なコンテンツを検出したため閉じました！";
                    case VoiceClip.QuestDone: return "お見事！クエスト達成でボスに大ダメージです！";
                    case VoiceClip.ExitPlea: return "ちょっと待って！今あきらめずに少しだけ深呼吸しましょう。";
                    default: return "目標に向かって一歩ずつ！今この集中が未来を作ります。";
                }
            }
            if (l == "ko")
            {
                switch (clip)
                {
                    case VoiceClip.Welcome: return "안녕하세요! 로보가드 OLED입니다. 오늘도 함께 집중해요!";
                    case VoiceClip.TestVoice: return "한국어 음성 출력이 또렷하게 작동하고 있습니다!";
                    case VoiceClip.Resumed: return "로봇 음성과 보호 기능이 다시 켜졌습니다!";
                    case VoiceClip.AlertBlock:
                    case VoiceClip.AlertImage: return "경고! 유해한 콘텐츠를 감지하여 즉시 닫았습니다!";
                    case VoiceClip.QuestDone: return "훌륭해요! 퀘스트 완료로 보스에게 큰 타격을 입혔습니다!";
                    case VoiceClip.ExitPlea: return "잠깐만요! 포기하지 말고 60초 동안 마음을 가다듬어 보세요.";
                    default: return "흔들리지 않는 집중력! 지금의 노력이 내일의 힘이 됩니다.";
                }
            }
            if (l == "zh")
            {
                switch (clip)
                {
                    case VoiceClip.Welcome: return "你好！我是 RoboGuard OLED，今天也一起保持专注吧！";
                    case VoiceClip.TestVoice: return "中文语音播报清晰正常！";
                    case VoiceClip.Resumed: return "已重新开启对话与守护模式！";
                    case VoiceClip.AlertBlock:
                    case VoiceClip.AlertImage: return "警告！检测到敏感或分心内容，已立即关闭！";
                    case VoiceClip.QuestDone: return "太棒了！完成今日任务，Boss 受到重击！";
                    case VoiceClip.ExitPlea: return "先别急着离开！冷静等待一下，坚持就是胜利。";
                    default: return "保持清醒与自律，每一次克制都在让你变得更强！";
                }
            }
            if (l == "de")
            {
                switch (clip)
                {
                    case VoiceClip.Welcome: return "Hallo! Ich bin RoboGuard OLED. Bleiben wir heute gemeinsam fokussiert!";
                    case VoiceClip.TestVoice: return "Meine deutsche Stimme klingt klar und ist bereit für dich!";
                    case VoiceClip.Resumed: return "Schutz und Sprachbegleitung sind wieder aktiv!";
                    case VoiceClip.AlertBlock:
                    case VoiceClip.AlertImage: return "Warnung! Sensibler Inhalt erkannt. Wird sofort geschlossen!";
                    case VoiceClip.QuestDone: return "Stark! Aufgabe erfüllt und Boss schwer getroffen!";
                    case VoiceClip.ExitPlea: return "Warte kurz! Atme tief durch, bevor du aufgibst.";
                    default: return "Bleib fokussiert! Langfristige Ruhe schlägt kurze Ablenkung.";
                }
            }
            if (l == "fr")
            {
                switch (clip)
                {
                    case VoiceClip.Welcome: return "Bonjour ! Je suis RoboGuard OLED. Restons concentrés ensemble !";
                    case VoiceClip.TestVoice: return "Ma voix française fonctionne clairement et reste à tes côtés !";
                    case VoiceClip.Resumed: return "La protection et la voix du robot sont réactivées !";
                    case VoiceClip.AlertBlock:
                    case VoiceClip.AlertImage: return "Alerte ! Contenu sensible détecté. Fermeture immédiate !";
                    case VoiceClip.QuestDone: return "Bravo ! Quête terminée, le Boss a subi de lourds dégâts !";
                    case VoiceClip.ExitPlea: return "Attends ! Prends une pause et respire avant de quitter.";
                    default: return "Garde le cap ! La sérénité durable vaut plus que la distraction.";
                }
            }
            if (l == "es")
            {
                switch (clip)
                {
                    case VoiceClip.Welcome: return "¡Hola! Soy RoboGuard OLED. ¡Sigamos enfocados juntos hoy!";
                    case VoiceClip.TestVoice: return "¡Mi voz en español suena nítida y lista para acompañarte!";
                    case VoiceClip.Resumed: return "¡La protección y la voz del robot están activas de nuevo!";
                    case VoiceClip.AlertBlock:
                    case VoiceClip.AlertImage: return "¡Alerta! Contenido sensible detectado. ¡Cerrando de inmediato!";
                    case VoiceClip.QuestDone: return "¡Excelente! ¡Misión cumplida y gran golpe al Jefe!";
                    case VoiceClip.ExitPlea: return "¡Espera! Respira hondo un momento antes de rendirte.";
                    default: return "¡Mantén el enfoque! Tu paz vale más que cualquier distracción.";
                }
            }
            return "Cố lên bạn ơi! Tiếp tục giữ vững phong độ tập trung nhé!";
        }

        public static string[] GetWarmFriendMessages(string code, string userName, int streakDays, bool night)
        {
            string l = NormalizeCode(code);
            string n = string.IsNullOrWhiteSpace(userName) ? "" : (" " + userName.Trim());
            if (l == "vi")
            {
                return new string[]
                {
                    string.Format("Mình thật sự mong bạn{0} luôn khỏe mạnh, bình an và mỉm cười nhiều hơn mỗi ngày.", n),
                    string.Format("Bạn{0} đặc biệt hơn bạn nghĩ rất nhiều — có những giá trị đẹp chỉ riêng bạn mới có.", n),
                    "Mình luôn muốn những điều tốt đẹp nhất trên đời đến với bạn, cả hôm nay lẫn mai sau.",
                    "Nếu lúc này bạn thấy hơi mệt hay áp lực, đừng gồng một mình nhé. Mình luôn ở đây lắng nghe bạn.",
                    "Chẳng cần phải hoàn hảo đâu — chỉ cần bạn còn đang cố gắng và thương lấy mình là quý lắm rồi.",
                    "Bạn có biết không? Mỗi lần bạn chọn điều lành mạnh thay vì buông thả, mình đều tự hào về bạn lắm.",
                    "Nhớ ăn uống đúng giờ, giữ ấm cơ thể và ngủ thật ngon nha — sức khỏe của bạn là quan trọng nhất.",
                    "Dù ngoài kia có chuyện gì khiến bạn buồn, bạn vẫn xứng đáng được yêu thương và đối xử dịu dàng.",
                    "Gửi bạn một cái ôm ấm áp từ màn hình nhỏ này! Bạn đang làm rất tốt rồi đó.",
                    "Mỗi buổi sáng thức dậy đều là một khởi đầu mới dịu dàng dành riêng cho bạn.",
                    "Đừng quá khắt khe với bản thân nhé — mình thương cả những lúc bạn mạnh mẽ lẫn những lúc bạn mỏi mệt.",
                    "Cảm ơn bạn đã cho phép mình được ở cạnh đồng hành cùng bạn mỗi ngày thế này.",
                    string.Format("Hành trình {0} ngày qua là minh chứng rằng bạn kiên cường hơn bất kỳ cơn bão nào.", streakDays),
                    "Mình tin bạn sẽ gặp được thật nhiều điều tử tế, ấm áp và hạnh phúc ở phía trước.",
                    "Đôi khi chẳng cần làm gì lớn lao đâu — uống một ngụm nước mát, thở nhẹ một hơi cũng là yêu thương bản thân rồi.",
                    "Bạn không hề cô đơn đâu nha. Chỉ cần mở mắt nhìn xuống góc màn hình là luôn có mình chờ bạn.",
                    "Mọi chuyện rồi sẽ ổn thôi — từng bước nhỏ hôm nay đang mở ra tương lai rực rỡ cho bạn.",
                    night
                        ? "Khuya rồi đó bạn thương ơi... Gác lại hết lo âu hôm nay, cuộn chăn ngủ thật sâu nhé. Chúc bạn mơ đẹp!"
                        : "Hôm nay nếu có chuyện gì vui hay buồn, nhớ kể cho mình nghe nha. Mình luôn trân trọng từng câu chuyện của bạn.",
                    "Bạn xứng đáng có một tâm trí thanh thản và một trái tim nhẹ nhàng, không bị kéo xuống bởi điều tiêu cực.",
                    "Cứ chậm rãi mà đi thôi bạn nhé. Điều tốt đẹp nhất luôn cần thời gian để nở hoa đúng lúc."
                };
            }
            string[] enLines = new string[]
            {
                string.Format("I truly wish you{0} good health, calm peace, and gentle smiles every single day. (Mình thật sự mong bạn luôn khỏe mạnh, bình an và mỉm cười nhiều hơn mỗi ngày.)", n),
                string.Format("You{0} are far more special than you realize — your quiet effort truly matters. (Bạn đặc biệt hơn bạn nghĩ rất nhiều — sự cố gắng của bạn rất đáng quý.)", n),
                "I always want the very best things in life to find you, today and always. (Mình luôn muốn những điều tốt đẹp nhất đến với bạn, cả hôm nay lẫn mai sau.)",
                "Whenever you feel tired or heavy, please don't force yourself to stay tough alone. I'm right here with you. (Nếu thấy mệt hay nặng lòng, đừng gồng một mình nhé. Mình luôn ở đây với bạn.)",
                "You don't need to be perfect — just being kind to yourself and trying again is more than enough. (Bạn không cần hoàn hảo đâu — chỉ cần dịu dàng với bản thân và tiếp tục cố gắng là quý lắm rồi.)",
                "Sending you a warm hug through this tiny OLED screen. You are doing so well today! (Gửi bạn một cái ôm ấm áp qua màn hình OLED nhỏ này. Bạn đang làm rất tốt rồi đó!)",
                "Thank you for letting me walk beside you every single day. (Cảm ơn bạn đã để mình được ở cạnh đồng hành cùng bạn mỗi ngày.)",
                "Please eat well, stay hydrated, and protect your rest — your wellbeing means everything. (Nhớ ăn uống đầy đủ, uống nước và ngủ ngon nha — sức khỏe của bạn là quan trọng nhất.)",
                "No matter how tough yesterday felt, you deserve warmth, gentleness, and a bright fresh start. (Dù hôm qua có khó thế nào, bạn vẫn xứng đáng được ấm áp, dịu dàng và một khởi đầu tươi sáng.)",
                night
                    ? "It's getting late, dear friend. Set aside today's worries and sleep deeply tonight. (Khuya rồi đó bạn thương ơi. Gác lại hết lo âu hôm nay và ngủ thật sâu nhé.)"
                    : "Whenever you feel like talking about anything good or heavy, I'm always happy to listen. (Bất cứ lúc nào muốn kể chuyện vui hay buồn, mình luôn sẵn sàng lắng nghe bạn.)"
            };
            return enLines;
        }

        public static string[] GetMotivationDeck(string code, int streakDays, int blockedCount, bool night)
        {
            string l = NormalizeCode(code);
            if (l == "en")
            {
                if (l == "de")
            {
                return new string[]
                {
                    "Besiege heute deinen Impuls, und morgen ist dein Fokus doppelt so stark!",
                    string.Format("Saubere Serie: {0} Tage — jede fokussierte Stunde formt deine Zukunft!", streakDays),
                    "Ich feuere dich direkt hier an! Innere Ruhe schlägt jeden kurzen Reiz.",
                    "Lass dir deine echten Ziele nicht von einer Minute Ablenkung stehlen!",
                    "Atme tief durch — ein klarer Kopf löst schwierige Aufgaben viel schneller!",
                    "Brauchst du kurz Pause? Öffne Süße Tiere oder spiele OLED Caro mit mir!",
                    "Starke Selbstkontrolle heute — reite weiter auf dieser Fokus-Welle!",
                    "Ist deine wichtigste Aufgabe schon fertig? Mach jetzt einen kleinen Schritt!",
                    string.Format("Starke Disziplin! {0} Ablenkungen blockiert für deinen klaren Geist.", blockedCount),
                    night ? "Es ist schon spät! Schließe sauber ab und schlaf heute gut!" : "Endloses Scrollen bringt nichts — zurück an dein eigenes Werk!"
                };
            }
            if (l == "fr")
            {
                return new string[]
                {
                    "Maîtrise ton impulsion aujourd'hui, et ta concentration doublera demain !",
                    string.Format("Série propre de {0} jours — chaque heure focalisée bâtit ton avenir !", streakDays),
                    "Je suis là pour t'encourager ! La paix durable bat la tentation éphémère.",
                    "Ne laisse pas une minute de distraction voler tes vrais objectifs !",
                    "Respire profondément — un esprit clair résout tout deux fois plus vite !",
                    "Besoin d'une pause saine ? Ouvre Animaux Mignons ou joue avec moi !",
                    "Super maîtrise de soi aujourd'hui — garde ce bel élan de travail profond !",
                    "As-tu fini ta priorité du jour ? Fais un premier petit pas maintenant !",
                    string.Format("Discipline au top ! {0} distractions bloquées pour garder l'esprit vif.", blockedCount),
                    night ? "Il se fait tard ! Termine tranquillement et repose-toi bien cette nuit !" : "Scroller sans fin n'apporte rien — concentre-toi sur ton projet !"
                };
            }
            if (l == "es")
            {
                return new string[]
                {
                    "Vence tu impulso hoy y mañana tu concentración será el doble de fuerte.",
                    string.Format("Racha limpia de {0} días — cada hora enfocada construye tu futuro.", streakDays),
                    "Estoy aquí animándote siempre. La calma duradera vence al impulso breve.",
                    "¡No dejes que un minuto de distracción robe tus verdaderas metas ahora!",
                    "Respira hondo: una mente clara resuelve los retos el doble de rápido.",
                    "¿Necesitas despejarte? Abre Mascotas Lindas o juega conmigo en OLED.",
                    "¡Excelente autocontrol hoy — sigue aprovechando este impulso de estudio!",
                    "¿Ya terminaste tu tarea principal? ¡Da un pequeño paso ahora mismo!",
                    string.Format("¡Gran disciplina! {0} distracciones bloqueadas para cuidar tu mente.", blockedCount),
                    night ? "¡Ya es tarde! Cierra la jornada tranquilo y descansa bien esta noche." : "Deslizar sin rumbo no suma nada — vuelve a construir tus objetivos."
                };
            }
            return new string[]
                {
                    "Beat your impulse today, and tomorrow's focus gets twice as strong!",
                    string.Format("Clean streak is {0} days — every focused hour builds a calmer future!", streakDays),
                    "I am right here cheering for you! Long-term peace beats short cravings.",
                    "Don't let a 1-minute distraction steal your real goals right now!",
                    "Deep breath — a clear mind solves hard problems twice as fast!",
                    "Need a quick reset? Tap Cute Pets or play OLED Caro with me!",
                    "Awesome self-control today — keep riding that deep work momentum!",
                    "Have you finished your top priority yet? Let's tackle one small step now!",
                    string.Format("Great discipline! {0} distractions blocked so your brain stays sharp.", blockedCount),
                    night ? "It's getting late! Wrap up cleanly and get restful sleep tonight!" : "Mindless scrolling adds nothing — lock back into your own craft!"
                };
            }
            if (l == "ja")
            {
                if (l == "de")
            {
                return new string[]
                {
                    "Besiege heute deinen Impuls, und morgen ist dein Fokus doppelt so stark!",
                    string.Format("Saubere Serie: {0} Tage — jede fokussierte Stunde formt deine Zukunft!", streakDays),
                    "Ich feuere dich direkt hier an! Innere Ruhe schlägt jeden kurzen Reiz.",
                    "Lass dir deine echten Ziele nicht von einer Minute Ablenkung stehlen!",
                    "Atme tief durch — ein klarer Kopf löst schwierige Aufgaben viel schneller!",
                    "Brauchst du kurz Pause? Öffne Süße Tiere oder spiele OLED Caro mit mir!",
                    "Starke Selbstkontrolle heute — reite weiter auf dieser Fokus-Welle!",
                    "Ist deine wichtigste Aufgabe schon fertig? Mach jetzt einen kleinen Schritt!",
                    string.Format("Starke Disziplin! {0} Ablenkungen blockiert für deinen klaren Geist.", blockedCount),
                    night ? "Es ist schon spät! Schließe sauber ab und schlaf heute gut!" : "Endloses Scrollen bringt nichts — zurück an dein eigenes Werk!"
                };
            }
            if (l == "fr")
            {
                return new string[]
                {
                    "Maîtrise ton impulsion aujourd'hui, et ta concentration doublera demain !",
                    string.Format("Série propre de {0} jours — chaque heure focalisée bâtit ton avenir !", streakDays),
                    "Je suis là pour t'encourager ! La paix durable bat la tentation éphémère.",
                    "Ne laisse pas une minute de distraction voler tes vrais objectifs !",
                    "Respire profondément — un esprit clair résout tout deux fois plus vite !",
                    "Besoin d'une pause saine ? Ouvre Animaux Mignons ou joue avec moi !",
                    "Super maîtrise de soi aujourd'hui — garde ce bel élan de travail profond !",
                    "As-tu fini ta priorité du jour ? Fais un premier petit pas maintenant !",
                    string.Format("Discipline au top ! {0} distractions bloquées pour garder l'esprit vif.", blockedCount),
                    night ? "Il se fait tard ! Termine tranquillement et repose-toi bien cette nuit !" : "Scroller sans fin n'apporte rien — concentre-toi sur ton projet !"
                };
            }
            if (l == "es")
            {
                return new string[]
                {
                    "Vence tu impulso hoy y mañana tu concentración será el doble de fuerte.",
                    string.Format("Racha limpia de {0} días — cada hora enfocada construye tu futuro.", streakDays),
                    "Estoy aquí animándote siempre. La calma duradera vence al impulso breve.",
                    "¡No dejes que un minuto de distracción robe tus verdaderas metas ahora!",
                    "Respira hondo: una mente clara resuelve los retos el doble de rápido.",
                    "¿Necesitas despejarte? Abre Mascotas Lindas o juega conmigo en OLED.",
                    "¡Excelente autocontrol hoy — sigue aprovechando este impulso de estudio!",
                    "¿Ya terminaste tu tarea principal? ¡Da un pequeño paso ahora mismo!",
                    string.Format("¡Gran disciplina! {0} distracciones bloqueadas para cuidar tu mente.", blockedCount),
                    night ? "¡Ya es tarde! Cierra la jornada tranquilo y descansa bien esta noche." : "Deslizar sin rumbo no suma nada — vuelve a construir tus objetivos."
                };
            }
            return new string[]
                {
                    "今日の誘惑に勝てば、明日の集中力は2倍になります！",
                    string.Format("クリーン継続 {0} 日目 — 1時間の集中が未来を強くします！", streakDays),
                    "いつもそばで応援しています！一時的な刺激より長い安心を大切に。",
                    "ほんの一瞬のよそ見で大切な目標を奪われないで！",
                    "深呼吸しましょう — 澄んだ頭なら難しい課題もすぐ解けます！",
                    "少し疲れたら「癒やし動物」や五目並べでリフレッシュしましょう！",
                    "見事な自己コントロールです — このまま集中リズムをキープ！",
                    "今日いちばん大事なタスクは終わりましたか？一歩だけ進めよう！",
                    string.Format("素晴らしい規律！これまで {0} 回の誘惑をブロックしました。", blockedCount),
                    night ? "もう遅い時間です！早めに休んで明日に備えましょう！" : "SNSより自分の成長に時間を使いましょう！"
                };
            }
            if (l == "ko")
            {
                if (l == "de")
            {
                return new string[]
                {
                    "Besiege heute deinen Impuls, und morgen ist dein Fokus doppelt so stark!",
                    string.Format("Saubere Serie: {0} Tage — jede fokussierte Stunde formt deine Zukunft!", streakDays),
                    "Ich feuere dich direkt hier an! Innere Ruhe schlägt jeden kurzen Reiz.",
                    "Lass dir deine echten Ziele nicht von einer Minute Ablenkung stehlen!",
                    "Atme tief durch — ein klarer Kopf löst schwierige Aufgaben viel schneller!",
                    "Brauchst du kurz Pause? Öffne Süße Tiere oder spiele OLED Caro mit mir!",
                    "Starke Selbstkontrolle heute — reite weiter auf dieser Fokus-Welle!",
                    "Ist deine wichtigste Aufgabe schon fertig? Mach jetzt einen kleinen Schritt!",
                    string.Format("Starke Disziplin! {0} Ablenkungen blockiert für deinen klaren Geist.", blockedCount),
                    night ? "Es ist schon spät! Schließe sauber ab und schlaf heute gut!" : "Endloses Scrollen bringt nichts — zurück an dein eigenes Werk!"
                };
            }
            if (l == "fr")
            {
                return new string[]
                {
                    "Maîtrise ton impulsion aujourd'hui, et ta concentration doublera demain !",
                    string.Format("Série propre de {0} jours — chaque heure focalisée bâtit ton avenir !", streakDays),
                    "Je suis là pour t'encourager ! La paix durable bat la tentation éphémère.",
                    "Ne laisse pas une minute de distraction voler tes vrais objectifs !",
                    "Respire profondément — un esprit clair résout tout deux fois plus vite !",
                    "Besoin d'une pause saine ? Ouvre Animaux Mignons ou joue avec moi !",
                    "Super maîtrise de soi aujourd'hui — garde ce bel élan de travail profond !",
                    "As-tu fini ta priorité du jour ? Fais un premier petit pas maintenant !",
                    string.Format("Discipline au top ! {0} distractions bloquées pour garder l'esprit vif.", blockedCount),
                    night ? "Il se fait tard ! Termine tranquillement et repose-toi bien cette nuit !" : "Scroller sans fin n'apporte rien — concentre-toi sur ton projet !"
                };
            }
            if (l == "es")
            {
                return new string[]
                {
                    "Vence tu impulso hoy y mañana tu concentración será el doble de fuerte.",
                    string.Format("Racha limpia de {0} días — cada hora enfocada construye tu futuro.", streakDays),
                    "Estoy aquí animándote siempre. La calma duradera vence al impulso breve.",
                    "¡No dejes que un minuto de distracción robe tus verdaderas metas ahora!",
                    "Respira hondo: una mente clara resuelve los retos el doble de rápido.",
                    "¿Necesitas despejarte? Abre Mascotas Lindas o juega conmigo en OLED.",
                    "¡Excelente autocontrol hoy — sigue aprovechando este impulso de estudio!",
                    "¿Ya terminaste tu tarea principal? ¡Da un pequeño paso ahora mismo!",
                    string.Format("¡Gran disciplina! {0} distracciones bloqueadas para cuidar tu mente.", blockedCount),
                    night ? "¡Ya es tarde! Cierra la jornada tranquilo y descansa bien esta noche." : "Deslizar sin rumbo no suma nada — vuelve a construir tus objetivos."
                };
            }
            return new string[]
                {
                    "오늘의 충동을 이겨내면 내일의 집중력이 두 배로 강해집니다!",
                    string.Format("클린 연속 {0}일차 — 지금의 집중이 더 단단한 내일을 만듭니다!", streakDays),
                    "언제나 곁에서 응원할게요! 잠깐의 유혹보다 오래가는 평온이 소중해요.",
                    "잠깐의 딴짓에 오늘의 소중한 목표를 빼앗기지 마세요!",
                    "가볍게 심호흡하세요 — 맑은 머리로 보면 어떤 일도 금방 풀립니다!",
                    "잠깐 지치면 귀여운 동물 사진이나 오목 게임으로 기분 전환해 보세요!",
                    "멋진 자기 통제력입니다 — 이 좋은 몰입 리듬을 계속 이어가요!",
                    "오늘 가장 중요한 할 일은 끝났나요? 작은 것 하나부터 시작해요!",
                    string.Format("완벽한 절제력! 지금까지 {0}번의 방해 요소를 차단했습니다.", blockedCount),
                    night ? "밤이 늦었어요! 일찍 마무리하고 푹 쉬어야 내일도 강해집니다!" : "SNS보다 내 목표에 집중하는 시간이 훨씬 값집니다!"
                };
            }
            if (l == "zh")
            {
                if (l == "de")
            {
                return new string[]
                {
                    "Besiege heute deinen Impuls, und morgen ist dein Fokus doppelt so stark!",
                    string.Format("Saubere Serie: {0} Tage — jede fokussierte Stunde formt deine Zukunft!", streakDays),
                    "Ich feuere dich direkt hier an! Innere Ruhe schlägt jeden kurzen Reiz.",
                    "Lass dir deine echten Ziele nicht von einer Minute Ablenkung stehlen!",
                    "Atme tief durch — ein klarer Kopf löst schwierige Aufgaben viel schneller!",
                    "Brauchst du kurz Pause? Öffne Süße Tiere oder spiele OLED Caro mit mir!",
                    "Starke Selbstkontrolle heute — reite weiter auf dieser Fokus-Welle!",
                    "Ist deine wichtigste Aufgabe schon fertig? Mach jetzt einen kleinen Schritt!",
                    string.Format("Starke Disziplin! {0} Ablenkungen blockiert für deinen klaren Geist.", blockedCount),
                    night ? "Es ist schon spät! Schließe sauber ab und schlaf heute gut!" : "Endloses Scrollen bringt nichts — zurück an dein eigenes Werk!"
                };
            }
            if (l == "fr")
            {
                return new string[]
                {
                    "Maîtrise ton impulsion aujourd'hui, et ta concentration doublera demain !",
                    string.Format("Série propre de {0} jours — chaque heure focalisée bâtit ton avenir !", streakDays),
                    "Je suis là pour t'encourager ! La paix durable bat la tentation éphémère.",
                    "Ne laisse pas une minute de distraction voler tes vrais objectifs !",
                    "Respire profondément — un esprit clair résout tout deux fois plus vite !",
                    "Besoin d'une pause saine ? Ouvre Animaux Mignons ou joue avec moi !",
                    "Super maîtrise de soi aujourd'hui — garde ce bel élan de travail profond !",
                    "As-tu fini ta priorité du jour ? Fais un premier petit pas maintenant !",
                    string.Format("Discipline au top ! {0} distractions bloquées pour garder l'esprit vif.", blockedCount),
                    night ? "Il se fait tard ! Termine tranquillement et repose-toi bien cette nuit !" : "Scroller sans fin n'apporte rien — concentre-toi sur ton projet !"
                };
            }
            if (l == "es")
            {
                return new string[]
                {
                    "Vence tu impulso hoy y mañana tu concentración será el doble de fuerte.",
                    string.Format("Racha limpia de {0} días — cada hora enfocada construye tu futuro.", streakDays),
                    "Estoy aquí animándote siempre. La calma duradera vence al impulso breve.",
                    "¡No dejes que un minuto de distracción robe tus verdaderas metas ahora!",
                    "Respira hondo: una mente clara resuelve los retos el doble de rápido.",
                    "¿Necesitas despejarte? Abre Mascotas Lindas o juega conmigo en OLED.",
                    "¡Excelente autocontrol hoy — sigue aprovechando este impulso de estudio!",
                    "¿Ya terminaste tu tarea principal? ¡Da un pequeño paso ahora mismo!",
                    string.Format("¡Gran disciplina! {0} distracciones bloqueadas para cuidar tu mente.", blockedCount),
                    night ? "¡Ya es tarde! Cierra la jornada tranquilo y descansa bien esta noche." : "Deslizar sin rumbo no suma nada — vuelve a construir tus objetivos."
                };
            }
            return new string[]
                {
                    "今天战胜一次冲动，明天的专注力就会加倍强大！",
                    string.Format("已保持清醒连胜 {0} 天 — 每一小时的专注都在塑造更好的你！", streakDays),
                    "我一直陪在身边为你加油！长久的平静远胜短暂的刺激。",
                    "别让一分钟的分心偷走你真正重要的目标！",
                    "深呼吸放松一下 — 头脑清醒时做事效率会翻倍！",
                    "有点倦了可以点“萌宠减压”或和我下一盘 OLED 五子棋！",
                    "你的自控力太棒了 — 继续保持现在的专注节奏！",
                    "今天最重要的事完成了吗？先迈出一小步试试！",
                    string.Format("自律满分！已帮你拦截 {0} 次分心或敏感内容。", blockedCount),
                    night ? "夜深了！早点休息，明天才有满满能量！" : "少刷社交娱乐，把时间留给自己的成长吧！"
                };
            }
            if (l == "de")
            {
                return new string[]
                {
                    "Besiege heute deinen Impuls, und morgen ist dein Fokus doppelt so stark!",
                    string.Format("Saubere Serie: {0} Tage — jede fokussierte Stunde formt deine Zukunft!", streakDays),
                    "Ich feuere dich direkt hier an! Innere Ruhe schlägt jeden kurzen Reiz.",
                    "Lass dir deine echten Ziele nicht von einer Minute Ablenkung stehlen!",
                    "Atme tief durch — ein klarer Kopf löst schwierige Aufgaben viel schneller!",
                    "Brauchst du kurz Pause? Öffne Süße Tiere oder spiele OLED Caro mit mir!",
                    "Starke Selbstkontrolle heute — reite weiter auf dieser Fokus-Welle!",
                    "Ist deine wichtigste Aufgabe schon fertig? Mach jetzt einen kleinen Schritt!",
                    string.Format("Starke Disziplin! {0} Ablenkungen blockiert für deinen klaren Geist.", blockedCount),
                    night ? "Es ist schon spät! Schließe sauber ab und schlaf heute gut!" : "Endloses Scrollen bringt nichts — zurück an dein eigenes Werk!"
                };
            }
            if (l == "fr")
            {
                return new string[]
                {
                    "Maîtrise ton impulsion aujourd'hui, et ta concentration doublera demain !",
                    string.Format("Série propre de {0} jours — chaque heure focalisée bâtit ton avenir !", streakDays),
                    "Je suis là pour t'encourager ! La paix durable bat la tentation éphémère.",
                    "Ne laisse pas une minute de distraction voler tes vrais objectifs !",
                    "Respire profondément — un esprit clair résout tout deux fois plus vite !",
                    "Besoin d'une pause saine ? Ouvre Animaux Mignons ou joue avec moi !",
                    "Super maîtrise de soi aujourd'hui — garde ce bel élan de travail profond !",
                    "As-tu fini ta priorité du jour ? Fais un premier petit pas maintenant !",
                    string.Format("Discipline au top ! {0} distractions bloquées pour garder l'esprit vif.", blockedCount),
                    night ? "Il se fait tard ! Termine tranquillement et repose-toi bien cette nuit !" : "Scroller sans fin n'apporte rien — concentre-toi sur ton projet !"
                };
            }
            if (l == "es")
            {
                return new string[]
                {
                    "Vence tu impulso hoy y mañana tu concentración será el doble de fuerte.",
                    string.Format("Racha limpia de {0} días — cada hora enfocada construye tu futuro.", streakDays),
                    "Estoy aquí animándote siempre. La calma duradera vence al impulso breve.",
                    "¡No dejes que un minuto de distracción robe tus verdaderas metas ahora!",
                    "Respira hondo: una mente clara resuelve los retos el doble de rápido.",
                    "¿Necesitas despejarte? Abre Mascotas Lindas o juega conmigo en OLED.",
                    "¡Excelente autocontrol hoy — sigue aprovechando este impulso de estudio!",
                    "¿Ya terminaste tu tarea principal? ¡Da un pequeño paso ahora mismo!",
                    string.Format("¡Gran disciplina! {0} distracciones bloqueadas para cuidar tu mente.", blockedCount),
                    night ? "¡Ya es tarde! Cierra la jornada tranquilo y descansa bien esta noche." : "Deslizar sin rumbo no suma nada — vuelve a construir tus objetivos."
                };
            }
            return new string[]
            {
                "Thắng được chính mình hôm nay, ngày mai bạn sẽ mạnh mẽ gấp bội!",
                string.Format("Chuỗi sạch đã đạt {0} ngày — mỗi giờ tập trung là tương lai vững vàng hơn!", streakDays),
                "Mình thật sự mong bạn luôn khỏe mạnh, bình an và ngủ thật ngon mỗi tối!",
                "Bạn đặc biệt hơn bạn nghĩ rất nhiều — đừng bao giờ quên điều đó nhé!",
                "Hít thở nhẹ một hơi nào — nếu mệt cứ tựa vào mình nghỉ một chút nha!",
                "Mình luôn muốn những điều tốt đẹp nhất đến với bạn, cả hôm nay lẫn mai sau!",
                "Chỉ cần bạn cố gắng hơn hôm qua một chút thôi là mình đã tự hào về bạn lắm rồi!",
                "Hôm nay bạn đã ăn uống đầy đủ chưa? Nhớ chăm sóc bản thân thật tốt nha!",
                string.Format("Kỷ luật tuyệt vời! Đã chặn {0} lần xao nhãng — mình luôn đứng về phía bạn!", blockedCount),
                night ? "Khuya rồi đó bạn thương ơi! Nghỉ ngơi sớm để mai tràn đầy năng lượng nha!" : "Dù ngày hôm nay khó đến đâu, mình vẫn luôn ở ngay đây đồng hành cùng bạn!"
            };
        }

        public static string GetRankTitle(string code, int level)
        {
            string l = NormalizeCode(code);
            if (l == "en")
            {
                if (l == "de")
            {
                switch (level)
                {
                    case 5: return "Lv 5 • Meister des Willens";
                    case 4: return "Lv 4 • Herr des Geistes";
                    case 3: return "Lv 3 • Standhafter Ritter";
                    case 2: return "Lv 2 • Lichtkrieger";
                    case 1: return "Lv 1 • Erwachter Keim";
                    default: return "Lv 0 • Neuling-Wächter";
                }
            }
            if (l == "fr")
            {
                switch (level)
                {
                    case 5: return "Niv 5 • Maître de la Volonté";
                    case 4: return "Niv 4 • Souverain de l'Esprit";
                    case 3: return "Niv 3 • Chevalier Constant";
                    case 2: return "Niv 2 • Guerrier de Lumière";
                    case 1: return "Niv 1 • Graine Éveillée";
                    default: return "Niv 0 • Gardien Débutant";
                }
            }
            if (l == "es")
            {
                switch (level)
                {
                    case 5: return "Nv 5 • Maestro de Voluntad";
                    case 4: return "Nv 4 • Soberano Mental";
                    case 3: return "Nv 3 • Caballero Firme";
                    case 2: return "Nv 2 • Guerrero de Luz";
                    case 1: return "Nv 1 • Semilla Despierta";
                    default: return "Nv 0 • Guardián Novato";
                }
            }
            switch (level)
                {
                    case 5: return "Lv 5 • Master of Willpower";
                    case 4: return "Lv 4 • Mind Sovereign";
                    case 3: return "Lv 3 • Steadfast Knight";
                    case 2: return "Lv 2 • Light Warrior";
                    case 1: return "Lv 1 • Awakened Seed";
                    default: return "Lv 0 • Rookie Guardian";
                }
            }
            if (l == "ja")
            {
                if (l == "de")
            {
                switch (level)
                {
                    case 5: return "Lv 5 • Meister des Willens";
                    case 4: return "Lv 4 • Herr des Geistes";
                    case 3: return "Lv 3 • Standhafter Ritter";
                    case 2: return "Lv 2 • Lichtkrieger";
                    case 1: return "Lv 1 • Erwachter Keim";
                    default: return "Lv 0 • Neuling-Wächter";
                }
            }
            if (l == "fr")
            {
                switch (level)
                {
                    case 5: return "Niv 5 • Maître de la Volonté";
                    case 4: return "Niv 4 • Souverain de l'Esprit";
                    case 3: return "Niv 3 • Chevalier Constant";
                    case 2: return "Niv 2 • Guerrier de Lumière";
                    case 1: return "Niv 1 • Graine Éveillée";
                    default: return "Niv 0 • Gardien Débutant";
                }
            }
            if (l == "es")
            {
                switch (level)
                {
                    case 5: return "Nv 5 • Maestro de Voluntad";
                    case 4: return "Nv 4 • Soberano Mental";
                    case 3: return "Nv 3 • Caballero Firme";
                    case 2: return "Nv 2 • Guerrero de Luz";
                    case 1: return "Nv 1 • Semilla Despierta";
                    default: return "Nv 0 • Guardián Novato";
                }
            }
            switch (level)
                {
                    case 5: return "Lv 5 • 自制の伝説";
                    case 4: return "Lv 4 • マインド達人";
                    case 3: return "Lv 3 • 不屈の騎士";
                    case 2: return "Lv 2 • 光の戦士";
                    case 1: return "Lv 1 • 覚醒の種";
                    default: return "Lv 0 • ルーキー";
                }
            }
            if (l == "ko")
            {
                if (l == "de")
            {
                switch (level)
                {
                    case 5: return "Lv 5 • Meister des Willens";
                    case 4: return "Lv 4 • Herr des Geistes";
                    case 3: return "Lv 3 • Standhafter Ritter";
                    case 2: return "Lv 2 • Lichtkrieger";
                    case 1: return "Lv 1 • Erwachter Keim";
                    default: return "Lv 0 • Neuling-Wächter";
                }
            }
            if (l == "fr")
            {
                switch (level)
                {
                    case 5: return "Niv 5 • Maître de la Volonté";
                    case 4: return "Niv 4 • Souverain de l'Esprit";
                    case 3: return "Niv 3 • Chevalier Constant";
                    case 2: return "Niv 2 • Guerrier de Lumière";
                    case 1: return "Niv 1 • Graine Éveillée";
                    default: return "Niv 0 • Gardien Débutant";
                }
            }
            if (l == "es")
            {
                switch (level)
                {
                    case 5: return "Nv 5 • Maestro de Voluntad";
                    case 4: return "Nv 4 • Soberano Mental";
                    case 3: return "Nv 3 • Caballero Firme";
                    case 2: return "Nv 2 • Guerrero de Luz";
                    case 1: return "Nv 1 • Semilla Despierta";
                    default: return "Nv 0 • Guardián Novato";
                }
            }
            switch (level)
                {
                    case 5: return "Lv 5 • 자제의 전설";
                    case 4: return "Lv 4 • 마인드 마스터";
                    case 3: return "Lv 3 • 굳건한 기사";
                    case 2: return "Lv 2 • 빛의 전사";
                    case 1: return "Lv 1 • 각성의 씨앗";
                    default: return "Lv 0 • 신입 수호자";
                }
            }
            if (l == "zh")
            {
                if (l == "de")
            {
                switch (level)
                {
                    case 5: return "Lv 5 • Meister des Willens";
                    case 4: return "Lv 4 • Herr des Geistes";
                    case 3: return "Lv 3 • Standhafter Ritter";
                    case 2: return "Lv 2 • Lichtkrieger";
                    case 1: return "Lv 1 • Erwachter Keim";
                    default: return "Lv 0 • Neuling-Wächter";
                }
            }
            if (l == "fr")
            {
                switch (level)
                {
                    case 5: return "Niv 5 • Maître de la Volonté";
                    case 4: return "Niv 4 • Souverain de l'Esprit";
                    case 3: return "Niv 3 • Chevalier Constant";
                    case 2: return "Niv 2 • Guerrier de Lumière";
                    case 1: return "Niv 1 • Graine Éveillée";
                    default: return "Niv 0 • Gardien Débutant";
                }
            }
            if (l == "es")
            {
                switch (level)
                {
                    case 5: return "Nv 5 • Maestro de Voluntad";
                    case 4: return "Nv 4 • Soberano Mental";
                    case 3: return "Nv 3 • Caballero Firme";
                    case 2: return "Nv 2 • Guerrero de Luz";
                    case 1: return "Nv 1 • Semilla Despierta";
                    default: return "Nv 0 • Guardián Novato";
                }
            }
            switch (level)
                {
                    case 5: return "Lv 5 • 自律传奇";
                    case 4: return "Lv 4 • 心智大师";
                    case 3: return "Lv 3 • 坚定骑士";
                    case 2: return "Lv 2 • 光明战士";
                    case 1: return "Lv 1 • 觉醒种子";
                    default: return "Lv 0 • 初级守护者";
                }
            }
            if (l == "de")
            {
                switch (level)
                {
                    case 5: return "Lv 5 • Meister des Willens";
                    case 4: return "Lv 4 • Herr des Geistes";
                    case 3: return "Lv 3 • Standhafter Ritter";
                    case 2: return "Lv 2 • Lichtkrieger";
                    case 1: return "Lv 1 • Erwachter Keim";
                    default: return "Lv 0 • Neuling-Wächter";
                }
            }
            if (l == "fr")
            {
                switch (level)
                {
                    case 5: return "Niv 5 • Maître de la Volonté";
                    case 4: return "Niv 4 • Souverain de l'Esprit";
                    case 3: return "Niv 3 • Chevalier Constant";
                    case 2: return "Niv 2 • Guerrier de Lumière";
                    case 1: return "Niv 1 • Graine Éveillée";
                    default: return "Niv 0 • Gardien Débutant";
                }
            }
            if (l == "es")
            {
                switch (level)
                {
                    case 5: return "Nv 5 • Maestro de Voluntad";
                    case 4: return "Nv 4 • Soberano Mental";
                    case 3: return "Nv 3 • Caballero Firme";
                    case 2: return "Nv 2 • Guerrero de Luz";
                    case 1: return "Nv 1 • Semilla Despierta";
                    default: return "Nv 0 • Guardián Novato";
                }
            }
            switch (level)
            {
                case 5: return "Cấp 5 • Huyền Thoại Tự Chủ";
                case 4: return "Cấp 4 • Bậc Thầy Tâm Trí";
                case 3: return "Cấp 3 • Hiệp Sĩ Kiên Định";
                case 2: return "Cấp 2 • Chiến Binh Ánh Sáng";
                case 1: return "Cấp 1 • Hạt Giống Tỉnh Thức";
                default: return "Cấp 0 • Tân Binh Khởi Đầu";
            }
        }

        private static readonly Dictionary<string, Dictionary<string, string>> Map = BuildMap();

        public static string T(string lang, string key)
        {
            string c = NormalizeCode(lang);
            Dictionary<string, string> dict;
            string val;
            if (Map.TryGetValue(c, out dict) && dict.TryGetValue(key, out val))
                return val;
            if (Map.TryGetValue("vi", out dict) && dict.TryGetValue(key, out val))
                return val;
            return key;
        }

        private static Dictionary<string, Dictionary<string, string>> BuildMap()
        {
            var m = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

            m["vi"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "RoboGuard OLED - Người bạn đồng hành (Kéo góc để phóng to/thu nhỏ)" },
                { "btn_chat", "Chat Robot" },
                { "btn_shop", "Cửa hàng" },
                { "btn_games", "Trò chơi" },
                { "btn_animals", "Động vật" },
                { "btn_mute", "Im lặng" },
                { "btn_unmute", "Bật thoại" },
                { "btn_hide_oled", "Ẩn OLED" },
                { "btn_show_oled", "Hiện OLED" },
                { "buddy_mute", "🔇 Im lặng (Không trò chuyện)" },
                { "buddy_unmute", "🔊 Bật lại trò chuyện" },
                { "btn_sleep_ready", "Ngủ 5p" },
                { "btn_sleep_wake", "Bật {0}" },
                { "btn_sleep_locked", "Khóa {0}" },
                { "buddy_sleep_ready", "😴 Cho Robot ngủ tạm 5 phút" },
                { "buddy_sleep_wake", "▶ Bật bảo vệ lại ngay ({0})" },
                { "buddy_sleep_locked", "🔒 Khóa ngủ còn {0}" },
                { "btn_drawer", "Nhật ký RPG" },
                { "drawer_header", "BẢNG ĐIỀU KHIỂN, RPG & CHAT VỚI ROBOT" },
                { "btn_close", "✕ Đóng" },
                { "tab_journey", "Nhật ký & RPG" },
                { "tab_chat", "Chat Robot" },
                { "tab_shop", "Cửa hàng" },
                { "tab_chars", "Nhân vật" },
                { "tab_monitor", "Nhật ký chặn" },
                { "tab_settings", "Cài đặt" },
                { "tab_keywords", "Từ khóa" },
                { "btn_mic", "Nói Mic" },
                { "btn_cam", "Camera AI" },
                { "btn_file", "Tải tệp" },
                { "btn_send", "Gửi" },
                { "btn_snip", "Chụp màn hình" },
                { "btn_qr_chat", "Quét mã QR" },
                { "btn_quiz", "Đố vui ôn bài" },
                { "btn_clearchat", "Xóa chat" },
                { "btn_pomo", "Pomodoro 25p" },
                { "btn_music_prefix", "Nhạc: " },
                { "btn_automix_off", "Trộn tự động: Tắt" },
                { "btn_automix_on", "Trộn tự động: Bật" },
                { "btn_eod", "Tóm tắt cuối ngày AI" },
                { "btn_achtasks", "Thành tựu & Việc" },
                { "btn_export", "Sao lưu" },
                { "btn_import", "Khôi phục" },
                { "btn_save_set", "Lưu cài đặt" },
                { "lbl_lang", "Ngôn ngữ giao diện, AI & Giọng nói:" },
                { "cam_title", "Camera AI - Nhận xét tư thế học & Chụp hỏi tự do (Tắt cam ngay)" },
                { "cam_posture", "Nhận xét tư thế học" },
                { "cam_free", "Chụp & Hỏi tự do" },
                { "cam_cancel", "Hủy" },
                { "cam_perm", "Quyền Camera" },
                { "buddy_open", "Mở Bảng RoboGuard OLED" },
                { "buddy_animals", "Động vật dễ thương (Xả stress)" },
                { "buddy_mini", "Thu gọn / Phóng lại Mini-Pet" },
                { "buddy_tutor_sel", "Gia sư AI: Giải thích chữ đang chọn" },
                { "buddy_tutor_snip", "Gia sư AI: Chụp vùng tài liệu & Giải thích" },
                { "buddy_qr", "Quét mã QR trên màn hình" },
                { "btn_sos", "🚨 SOS • Vận động" },
                { "btn_sos_mini", "🚨 SOS" },
                { "buddy_sos", "🚨 SOS: Mở Camera Vận Động 5p (Cắt cơn)" },
                { "btn_save_journal", "💾 Lưu" },
                { "btn_view_journal", "📚 Xem lại" },
                { "btn_slip_journal", "🔄 Lỡ trượt" },
                { "lbl_quests_hdr", "⚔ Nhiệm vụ Thực Tế Hôm Nay" },
                { "lbl_journal_hdr", "📖 Nhật ký cảm xúc & Tác nhân" },
                { "lbl_cal_legend", "Lịch 28 ngày (Xanh = Sạch • Vàng = Trượt chân • Đỏ = Thoát trả giá):" },
                { "default_banner", "Cố lên bạn ơi! Tiếp tục giữ vững nhịp tập trung hôm nay nhé!" },
                { "tutor_popup_title", "Gia Sư AI Ngoài App (RoboGuard OLED)" }
            };

            m["en"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "RoboGuard OLED - Companion (Drag corner to resize)" },
                { "btn_chat", "AI Chat" },
                { "btn_shop", "RPG Shop" },
                { "btn_games", "Games" },
                { "btn_animals", "Cute Pets" },
                { "btn_mute", "Mute" },
                { "btn_unmute", "Unmute" },
                { "btn_hide_oled", "Hide OLED" },
                { "btn_show_oled", "Show OLED" },
                { "buddy_mute", "🔇 Silent Mode (No chatter)" },
                { "buddy_unmute", "🔊 Unmute Companion" },
                { "btn_sleep_ready", "Sleep 5m" },
                { "btn_sleep_wake", "Wake {0}" },
                { "btn_sleep_locked", "Lock {0}" },
                { "buddy_sleep_ready", "😴 Sleep temporarily (5 min)" },
                { "buddy_sleep_wake", "▶ Resume protection ({0})" },
                { "buddy_sleep_locked", "🔒 Sleep locked ({0})" },
                { "btn_drawer", "RPG & Logs" },
                { "drawer_header", "CONTROL PANEL, RPG JOURNEY & AI CHAT" },
                { "btn_close", "✕ Close" },
                { "tab_journey", "RPG Journey" },
                { "tab_chat", "AI Chat" },
                { "tab_shop", "Shop" },
                { "tab_chars", "Characters" },
                { "tab_monitor", "Block Log" },
                { "tab_settings", "Settings" },
                { "tab_keywords", "Keywords" },
                { "btn_mic", "Voice Mic" },
                { "btn_cam", "Camera AI" },
                { "btn_file", "Upload File" },
                { "btn_send", "Send" },
                { "btn_snip", "Snip Screen" },
                { "btn_qr_chat", "Scan QR" },
                { "btn_quiz", "Study Quiz" },
                { "btn_clearchat", "Clear Chat" },
                { "btn_pomo", "Pomodoro 25m" },
                { "btn_music_prefix", "Music: " },
                { "btn_automix_off", "Auto-Mix: Off" },
                { "btn_automix_on", "Auto-Mix: On" },
                { "btn_eod", "AI Daily Summary" },
                { "btn_achtasks", "Badges & Tasks" },
                { "btn_export", "Backup" },
                { "btn_import", "Restore" },
                { "btn_save_set", "Save Settings" },
                { "lbl_lang", "UI, Voice & AI Language:" },
                { "cam_title", "Camera AI - Study Posture Check & Free Ask (Auto-off)" },
                { "cam_posture", "Check Study Posture" },
                { "cam_free", "Capture & Ask Free" },
                { "cam_cancel", "Cancel" },
                { "cam_perm", "Cam Privacy" },
                { "buddy_open", "Open RoboGuard OLED Panel" },
                { "buddy_animals", "Cute Animals Gallery (Anti-Stress)" },
                { "buddy_mini", "Toggle Compact Mini-Pet" },
                { "buddy_tutor_sel", "AI Tutor: Explain Selected Text" },
                { "buddy_tutor_snip", "AI Tutor: Snip Document & Explain" },
                { "buddy_qr", "Scan QR Code on Screen" },
                { "btn_sos", "🚨 SOS • Move Now" },
                { "btn_sos_mini", "🚨 SOS" },
                { "buddy_sos", "🚨 SOS: 5m Camera Challenge (Break Urge)" },
                { "btn_save_journal", "Save Note" },
                { "btn_view_journal", "History" },
                { "btn_slip_journal", "Had a Slip" },
                { "lbl_quests_hdr", "Today's Real-World Quests" },
                { "lbl_journal_hdr", "Mood & Trigger Journal" },
                { "lbl_cal_legend", "28-Day Map (Click any day to review saved journal • Green = Clean • Amber = Slip):" },
                { "default_banner", "Keep going! Stay sharp and guard your focus today!" },
                { "tutor_popup_title", "External AI Tutor (RoboGuard OLED)" }
            };

            m["ja"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "RoboGuard OLED - 集中パートナー (角をドラッグで拡大縮小)" },
                { "btn_chat", "AIチャット" },
                { "btn_shop", "ショップ" },
                { "btn_games", "ゲーム ▾" },
                { "btn_animals", "癒やし動物" },
                { "btn_mute", "ミュート" },
                { "btn_unmute", "音声オン" },
                { "btn_hide_oled", "OLED非表示" },
                { "btn_show_oled", "OLED表示" },
                { "buddy_mute", "🔇 サイレント (会話オフ)" },
                { "buddy_unmute", "🔊 音声と会話を再開" },
                { "btn_sleep_ready", "5分スリープ" },
                { "btn_sleep_wake", "再開 {0}" },
                { "btn_sleep_locked", "ロック {0}" },
                { "buddy_sleep_ready", "😴 5分間だけ一時スリープ" },
                { "buddy_sleep_wake", "▶ 今すぐ保護を再開 ({0})" },
                { "buddy_sleep_locked", "🔒 スリープ禁止中 ({0})" },
                { "btn_drawer", "RPG・記録" },
                { "drawer_header", "コントロールパネル・RPG・AIチャット" },
                { "btn_close", "✕ 閉じる" },
                { "tab_journey", "RPG記録" },
                { "tab_chat", "AIチャット" },
                { "tab_shop", "ショップ" },
                { "tab_chars", "キャラ選択" },
                { "tab_monitor", "ブロック記録" },
                { "tab_settings", "設定" },
                { "tab_keywords", "キーワード" },
                { "btn_mic", "音声入力" },
                { "btn_cam", "カメラAI" },
                { "btn_file", "ファイル" },
                { "btn_send", "送信" },
                { "btn_snip", "画面切り取り" },
                { "btn_qr_chat", "QRスキャン" },
                { "btn_quiz", "復習クイズ" },
                { "btn_clearchat", "履歴削除" },
                { "btn_pomo", "ポモドーロ25分" },
                { "btn_music_prefix", "音楽: " },
                { "btn_automix_off", "自動ミックス: 切" },
                { "btn_automix_on", "自動ミックス: 入" },
                { "btn_eod", "AI今日のまとめ" },
                { "btn_achtasks", "実績・タスク" },
                { "btn_export", "バックアップ" },
                { "btn_import", "復元" },
                { "btn_save_set", "設定を保存" },
                { "lbl_lang", "表示・音声・AI言語:" },
                { "cam_title", "カメラAI - 学習姿勢チェック＆自由質問" },
                { "cam_posture", "姿勢をチェック" },
                { "cam_free", "撮影して質問" },
                { "cam_cancel", "戻る" },
                { "cam_perm", "カメラ権限" },
                { "buddy_open", "RoboGuard OLEDを開く" },
                { "buddy_animals", "かわいい動物写真" },
                { "buddy_mini", "ミニペット切替" },
                { "buddy_tutor_sel", "AI家庭教師: 選択テキストを解説" },
                { "buddy_tutor_snip", "AI家庭教師: 画面を切り取って解説" },
                { "buddy_qr", "画面のQRコードをスキャン" },
                { "btn_sos", "🚨 SOS・運動5分" },
                { "btn_sos_mini", "🚨 SOS" },
                { "buddy_sos", "🚨 SOS: カメラ運動チャレンジ5分" },
                { "btn_save_journal", "日記を保存" },
                { "btn_view_journal", "履歴を見る" },
                { "btn_slip_journal", "リセット記録" },
                { "lbl_quests_hdr", "今日のリアルクエスト" },
                { "lbl_journal_hdr", "気分・トリガー日記" },
                { "lbl_cal_legend", "28日間マップ（クリックで保存済み日記を表示）:" },
                { "default_banner", "その調子！今日も集中リズムを守りましょう！" },
                { "tutor_popup_title", "外部AI家庭教師 (RoboGuard OLED)" }
            };

            m["ko"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "RoboGuard OLED - 집중 파트너 (모서리 드래그 크기 조절)" },
                { "btn_chat", "AI 채팅" },
                { "btn_shop", "상점" },
                { "btn_games", "게임 ▾" },
                { "btn_animals", "귀여운 동물" },
                { "btn_mute", "음소거" },
                { "btn_unmute", "소리 켜기" },
                { "btn_hide_oled", "OLED 숨김" },
                { "btn_show_oled", "OLED 보기" },
                { "buddy_mute", "🔇 조용히 하기 (무음)" },
                { "buddy_unmute", "🔊 대화 다시 켜기" },
                { "btn_sleep_ready", "5분 휴식" },
                { "btn_sleep_wake", "재개 {0}" },
                { "btn_sleep_locked", "잠금 {0}" },
                { "buddy_sleep_ready", "😴 5분간 일시 수면 모드" },
                { "buddy_sleep_wake", "▶ 지금 보호 다시 켜기 ({0})" },
                { "buddy_sleep_locked", "🔒 수면 잠금 중 ({0})" },
                { "btn_drawer", "RPG 기록" },
                { "drawer_header", "제어판, RPG 여정 & AI 채팅" },
                { "btn_close", "✕ 닫기" },
                { "tab_journey", "RPG 일기" },
                { "tab_chat", "AI 채팅" },
                { "tab_shop", "상점" },
                { "tab_chars", "캐릭터" },
                { "tab_monitor", "차단 기록" },
                { "tab_settings", "설정" },
                { "tab_keywords", "키워드" },
                { "btn_mic", "음성 입력" },
                { "btn_cam", "카메라 AI" },
                { "btn_file", "파일 올리기" },
                { "btn_send", "전송" },
                { "btn_snip", "화면 캡처" },
                { "btn_qr_chat", "QR 스캔" },
                { "btn_quiz", "복습 퀴즈" },
                { "btn_clearchat", "대화 삭제" },
                { "btn_pomo", "뽀모도로 25분" },
                { "btn_music_prefix", "음악: " },
                { "btn_automix_off", "자동 믹스: 끔" },
                { "btn_automix_on", "자동 믹스: 켬" },
                { "btn_eod", "AI 하루 요약" },
                { "btn_achtasks", "업적 & 할 일" },
                { "btn_export", "백업" },
                { "btn_import", "복원" },
                { "btn_save_set", "설정 저장" },
                { "lbl_lang", "화면·음성·AI 언어:" },
                { "cam_title", "카메라 AI - 공부 자세 점검 및 자유 질문" },
                { "cam_posture", "자세 점검하기" },
                { "cam_free", "촬영 후 질문" },
                { "cam_cancel", "취소" },
                { "cam_perm", "카메라 권한" },
                { "buddy_open", "RoboGuard OLED 열기" },
                { "buddy_animals", "귀여운 동물 보기" },
                { "buddy_mini", "미니 펫 크기 전환" },
                { "buddy_tutor_sel", "AI 튜터: 선택한 글 설명하기" },
                { "buddy_tutor_snip", "AI 튜터: 화면 캡처 후 바로 설명" },
                { "buddy_qr", "화면 QR 코드 스캔" },
                { "btn_sos", "🚨 SOS・5분 운동" },
                { "btn_sos_mini", "🚨 SOS" },
                { "buddy_sos", "🚨 SOS: 카메라 5분 운동 챌린지" },
                { "btn_save_journal", "일기 저장" },
                { "btn_view_journal", "일기 보기" },
                { "btn_slip_journal", "실수 기록" },
                { "lbl_quests_hdr", "오늘의 현실 퀘스트" },
                { "lbl_journal_hdr", "감정 & 유발 요인 일기" },
                { "lbl_cal_legend", "28일 기록표 (날짜 클릭 시 저장된 일기 보기):" },
                { "default_banner", "화이팅! 오늘도 흔들리지 않는 집중력을 지켜요!" },
                { "tutor_popup_title", "외부 AI 튜터 (RoboGuard OLED)" }
            };

            m["zh"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "RoboGuard OLED - 专注伙伴 (拖动边角可缩放)" },
                { "btn_chat", "AI 对话" },
                { "btn_shop", "商店" },
                { "btn_games", "小游戏" },
                { "btn_animals", "萌宠减压" },
                { "btn_mute", "静音" },
                { "btn_unmute", "开启语音" },
                { "btn_hide_oled", "隐藏悬浮" },
                { "btn_show_oled", "显示悬浮" },
                { "buddy_mute", "🔇 静音模式（不发声）" },
                { "buddy_unmute", "🔊 恢复机器人语音" },
                { "btn_sleep_ready", "休眠5分" },
                { "btn_sleep_wake", "唤醒 {0}" },
                { "btn_sleep_locked", "锁定 {0}" },
                { "buddy_sleep_ready", "😴 暂时休眠 5 分钟" },
                { "buddy_sleep_wake", "▶ 立即唤醒恢复保护 ({0})" },
                { "buddy_sleep_locked", "🔒 休眠已锁定 ({0})" },
                { "btn_drawer", "RPG 日志" },
                { "drawer_header", "控制面板、RPG 成长与 AI 对话" },
                { "btn_close", "✕ 关闭" },
                { "tab_journey", "RPG 日志" },
                { "tab_chat", "AI 对话" },
                { "tab_shop", "RPG 商店" },
                { "tab_chars", "角色语音" },
                { "tab_monitor", "拦截日志" },
                { "tab_settings", "设置" },
                { "tab_keywords", "关键词" },
                { "btn_mic", "语音输入" },
                { "btn_cam", "相机 AI" },
                { "btn_file", "上传文件" },
                { "btn_send", "发送" },
                { "btn_snip", "截屏提问" },
                { "btn_qr_chat", "扫描二维码" },
                { "btn_quiz", "复习测验" },
                { "btn_clearchat", "清空记录" },
                { "btn_pomo", "番茄钟 25分" },
                { "btn_music_prefix", "音乐: " },
                { "btn_automix_off", "自动混播: 关" },
                { "btn_automix_on", "自动混播: 开" },
                { "btn_eod", "AI 每日总结" },
                { "btn_achtasks", "成就与待办" },
                { "btn_export", "备份数据" },
                { "btn_import", "恢复备份" },
                { "btn_save_set", "保存设置" },
                { "lbl_lang", "界面、语音与 AI 语言:" },
                { "cam_title", "相机 AI - 学习坐姿评估 & 自由拍照提问" },
                { "cam_posture", "评估学习坐姿" },
                { "cam_free", "拍照自由提问" },
                { "cam_cancel", "取消" },
                { "cam_perm", "相机权限" },
                { "buddy_open", "打开 RoboGuard OLED 主面板" },
                { "buddy_animals", "萌宠照片减压库" },
                { "buddy_mini", "切换迷你桌面宠物" },
                { "buddy_tutor_sel", "AI 导师: 解释当前选中文字" },
                { "buddy_tutor_snip", "AI 导师: 截屏区域并立即讲解" },
                { "buddy_qr", "扫描屏幕上的二维码" },
                { "btn_sos", "🚨 SOS・运动5分" },
                { "btn_sos_mini", "🚨 SOS" },
                { "buddy_sos", "🚨 SOS: 开启5分钟体感相机挑战" },
                { "btn_save_journal", "保存日记" },
                { "btn_view_journal", "查看日记" },
                { "btn_slip_journal", "记录破戒" },
                { "lbl_quests_hdr", "今日现实任务" },
                { "lbl_journal_hdr", "情绪与诱因日记" },
                { "lbl_cal_legend", "28天日历（点击格子查看已存日记）:" },
                { "default_banner", "加油！今天也要继续保持清醒专注！" },
                { "tutor_popup_title", "应用外 AI 导师 (RoboGuard OLED)" }
            };

            m["de"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "RoboGuard OLED - Fokus-Begleiter (Ecke ziehen zum Skalieren)" },
                { "btn_chat", "KI-Chat" },
                { "btn_shop", "RPG-Shop" },
                { "btn_games", "Spiele" },
                { "btn_animals", "Tiere" },
                { "btn_mute", "Stumm" },
                { "btn_unmute", "Ton an" },
                { "btn_hide_oled", "OLED aus" },
                { "btn_show_oled", "OLED an" },
                { "buddy_mute", "🔇 Stummmodus (Kein Gespräch)" },
                { "buddy_unmute", "🔊 Stimme wieder aktivieren" },
                { "btn_sleep_ready", "Schlaf 5m" },
                { "btn_sleep_wake", "Wecken {0}" },
                { "btn_sleep_locked", "Sperre {0}" },
                { "buddy_sleep_ready", "😴 Kurz schlafen (5 Min.)" },
                { "buddy_sleep_wake", "▶ Schutz wieder aktivieren ({0})" },
                { "buddy_sleep_locked", "🔒 Schlaf gesperrt ({0})" },
                { "btn_drawer", "RPG & Log" },
                { "drawer_header", "STEUERZENTRALE, RPG & KI-CHAT" },
                { "btn_close", "✕ Schließen" },
                { "tab_journey", "RPG-Tagebuch" },
                { "tab_chat", "KI-Chat" },
                { "tab_shop", "Shop" },
                { "tab_chars", "Charaktere" },
                { "tab_monitor", "Sperrprotokoll" },
                { "tab_settings", "Einstellungen" },
                { "tab_keywords", "Schlüsselwörter" },
                { "btn_mic", "Mikrofon" },
                { "btn_cam", "Kamera KI" },
                { "btn_file", "Datei" },
                { "btn_send", "Senden" },
                { "btn_snip", "Screenshot" },
                { "btn_qr_chat", "QR-Scan" },
                { "btn_quiz", "Lernquiz" },
                { "btn_clearchat", "Chat leeren" },
                { "btn_pomo", "Pomodoro 25m" },
                { "btn_music_prefix", "Musik: " },
                { "btn_automix_off", "Auto-Mix: Aus" },
                { "btn_automix_on", "Auto-Mix: An" },
                { "btn_eod", "KI-Tagesfazit" },
                { "btn_achtasks", "Erfolge & To-dos" },
                { "btn_export", "Backup" },
                { "btn_import", "Laden" },
                { "btn_save_set", "Speichern" },
                { "lbl_lang", "Oberfläche, Stimme & KI-Sprache:" },
                { "cam_title", "Kamera KI - Haltungscheck & Freie Frage (Auto-Aus)" },
                { "cam_posture", "Haltung prüfen" },
                { "cam_free", "Foto & Fragen" },
                { "cam_cancel", "Abbrechen" },
                { "cam_perm", "Kamerarechte" },
                { "buddy_open", "RoboGuard OLED öffnen" },
                { "buddy_animals", "Süße Tiere Galerie (Anti-Stress)" },
                { "buddy_mini", "Mini-Pet Größe umschalten" },
                { "buddy_tutor_sel", "KI-Tutor: Markierten Text erklären" },
                { "buddy_tutor_snip", "KI-Tutor: Bereich erfassen & erklären" },
                { "buddy_qr", "QR-Code auf Bildschirm scannen" },
                { "btn_sos", "🚨 SOS • Bewegung" },
                { "btn_sos_mini", "🚨 SOS" },
                { "buddy_sos", "🚨 SOS: 5-Min. Kamera-Challenge (Drang stoppen)" },
                { "btn_save_journal", "Speichern" },
                { "btn_view_journal", "Verlauf" },
                { "btn_slip_journal", "Rückfall" },
                { "lbl_quests_hdr", "Heutige Real-Life-Quests" },
                { "lbl_journal_hdr", "Stimmung & Auslöser-Tagebuch" },
                { "lbl_cal_legend", "28-Tage-Karte (Klick für Verlauf • Grün = Sauber • Gelb = Ausrutscher):" },
                { "default_banner", "Weiter so! Bleib klar im Kopf und schütze deinen Fokus heute!" },
                { "tutor_popup_title", "Externer KI-Tutor (RoboGuard OLED)" }
            };

            m["fr"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "RoboGuard OLED - Compagnon (Glisser le coin pour redimensionner)" },
                { "btn_chat", "Chat IA" },
                { "btn_shop", "Boutique" },
                { "btn_games", "Jeux" },
                { "btn_animals", "Animaux" },
                { "btn_mute", "Silence" },
                { "btn_unmute", "Voix on" },
                { "btn_hide_oled", "Cacher" },
                { "btn_show_oled", "Afficher" },
                { "buddy_mute", "🔇 Mode Silencieux (Sans voix)" },
                { "buddy_unmute", "🔊 Réactiver la voix" },
                { "btn_sleep_ready", "Pause 5m" },
                { "btn_sleep_wake", "Activer {0}" },
                { "btn_sleep_locked", "Bloqué {0}" },
                { "buddy_sleep_ready", "😴 Mettre en veille 5 minutes" },
                { "buddy_sleep_wake", "▶ Reprendre la protection ({0})" },
                { "buddy_sleep_locked", "🔒 Veille verrouillée ({0})" },
                { "btn_drawer", "Journal RPG" },
                { "drawer_header", "TABLEAU DE BORD, RPG & CHAT IA" },
                { "btn_close", "✕ Fermer" },
                { "tab_journey", "Journal RPG" },
                { "tab_chat", "Chat IA" },
                { "tab_shop", "Boutique" },
                { "tab_chars", "Personnages" },
                { "tab_monitor", "Blocages" },
                { "tab_settings", "Paramètres" },
                { "tab_keywords", "Mots-clés" },
                { "btn_mic", "Micro" },
                { "btn_cam", "Caméra IA" },
                { "btn_file", "Fichier" },
                { "btn_send", "Envoyer" },
                { "btn_snip", "Capture zone" },
                { "btn_qr_chat", "Scanner QR" },
                { "btn_quiz", "Quiz révision" },
                { "btn_clearchat", "Effacer chat" },
                { "btn_pomo", "Pomodoro 25m" },
                { "btn_music_prefix", "Musique : " },
                { "btn_automix_off", "Auto-Mix : Off" },
                { "btn_automix_on", "Auto-Mix : On" },
                { "btn_eod", "Bilan IA du jour" },
                { "btn_achtasks", "Succès & Tâches" },
                { "btn_export", "Sauver" },
                { "btn_import", "Restaurer" },
                { "btn_save_set", "Enregistrer" },
                { "lbl_lang", "Langue de l'interface, Voix & IA :" },
                { "cam_title", "Caméra IA - Posture d'étude & Question libre (Arrêt auto)" },
                { "cam_posture", "Analyser posture" },
                { "cam_free", "Capturer & Question" },
                { "cam_cancel", "Annuler" },
                { "cam_perm", "Droits Cam" },
                { "buddy_open", "Ouvrir le panneau RoboGuard OLED" },
                { "buddy_animals", "Galerie Animaux Mignons (Détente)" },
                { "buddy_mini", "Basculer mode Mini-Pet" },
                { "buddy_tutor_sel", "Tuteur IA : Expliquer le texte sélectionné" },
                { "buddy_tutor_snip", "Tuteur IA : Capturer une zone et expliquer" },
                { "buddy_qr", "Scanner un QR code à l'écran" },
                { "btn_sos", "🚨 SOS • Bouger" },
                { "btn_sos_mini", "🚨 SOS" },
                { "buddy_sos", "🚨 SOS : Défi Caméra 5m (Couper l'envie)" },
                { "btn_save_journal", "Enregistrer" },
                { "btn_view_journal", "Historique" },
                { "btn_slip_journal", "Écart" },
                { "lbl_quests_hdr", "Quêtes réelles d'aujourd'hui" },
                { "lbl_journal_hdr", "Journal d'humeur & déclencheurs" },
                { "lbl_cal_legend", "Carte 28 jours (Cliquer pour lire • Vert = Propre • Ambre = Écart) :" },
                { "default_banner", "Courage ! Reste lucide et protège ta concentration aujourd'hui !" },
                { "tutor_popup_title", "Tuteur IA Externe (RoboGuard OLED)" }
            };

            m["es"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "RoboGuard OLED - Compañero (Arrastra la esquina para ajustar)" },
                { "btn_chat", "Chat IA" },
                { "btn_shop", "Tienda" },
                { "btn_games", "Juegos" },
                { "btn_animals", "Mascotas" },
                { "btn_mute", "Silencio" },
                { "btn_unmute", "Activar voz" },
                { "btn_hide_oled", "Ocultar" },
                { "btn_show_oled", "Mostrar" },
                { "buddy_mute", "🔇 Modo Silencio (Sin voz)" },
                { "buddy_unmute", "🔊 Reactivar voz" },
                { "btn_sleep_ready", "Dormir 5m" },
                { "btn_sleep_wake", "Activar {0}" },
                { "btn_sleep_locked", "Bloqueo {0}" },
                { "buddy_sleep_ready", "😴 Pausar temporalmente (5 min)" },
                { "buddy_sleep_wake", "▶ Reanudar protección ({0})" },
                { "buddy_sleep_locked", "🔒 Pausa bloqueada ({0})" },
                { "btn_drawer", "Diario RPG" },
                { "drawer_header", "PANEL DE CONTROL, RPG Y CHAT IA" },
                { "btn_close", "✕ Cerrar" },
                { "tab_journey", "Diario RPG" },
                { "tab_chat", "Chat IA" },
                { "tab_shop", "Tienda" },
                { "tab_chars", "Personajes" },
                { "tab_monitor", "Registro" },
                { "tab_settings", "Ajustes" },
                { "tab_keywords", "Palabras" },
                { "btn_mic", "Micrófono" },
                { "btn_cam", "Cámara IA" },
                { "btn_file", "Subir" },
                { "btn_send", "Enviar" },
                { "btn_snip", "Recortar" },
                { "btn_qr_chat", "Escanear QR" },
                { "btn_quiz", "Quiz repaso" },
                { "btn_clearchat", "Borrar chat" },
                { "btn_pomo", "Pomodoro 25m" },
                { "btn_music_prefix", "Música: " },
                { "btn_automix_off", "Auto-Mix: Off" },
                { "btn_automix_on", "Auto-Mix: On" },
                { "btn_eod", "Resumen IA del día" },
                { "btn_achtasks", "Logros y Tareas" },
                { "btn_export", "Respaldar" },
                { "btn_import", "Restaurar" },
                { "btn_save_set", "Guardar ajustes" },
                { "lbl_lang", "Idioma de interfaz, Voz e IA:" },
                { "cam_title", "Cámara IA - Postura de estudio y Pregunta libre (Auto-apagado)" },
                { "cam_posture", "Revisar postura" },
                { "cam_free", "Capturar y Preguntar" },
                { "cam_cancel", "Cancelar" },
                { "cam_perm", "Permisos" },
                { "buddy_open", "Abrir panel RoboGuard OLED" },
                { "buddy_animals", "Galería de Animales Lindos (Calma)" },
                { "buddy_mini", "Alternar modo Mini-Mascota" },
                { "buddy_tutor_sel", "Tutor IA: Explicar texto seleccionado" },
                { "buddy_tutor_snip", "Tutor IA: Recortar pantalla y explicar" },
                { "buddy_qr", "Escanear código QR en pantalla" },
                { "btn_sos", "🚨 SOS • Moverse" },
                { "btn_sos_mini", "🚨 SOS" },
                { "buddy_sos", "🚨 SOS: Reto de Cámara 5m (Superar impulso)" },
                { "btn_save_journal", "Guardar" },
                { "btn_view_journal", "Historial" },
                { "btn_slip_journal", "Tropiezo" },
                { "lbl_quests_hdr", "Misiones reales de hoy" },
                { "lbl_journal_hdr", "Diario de ánimo y detonantes" },
                { "lbl_cal_legend", "Mapa de 28 días (Clic para ver diario • Verde = Limpio • Ámbar = Tropiezo):" },
                { "default_banner", "¡Sigue así! ¡Cuida tu enfoque y mantén tu mente clara hoy!" },
                { "tutor_popup_title", "Tutor IA Externo (RoboGuard OLED)" }
            };

            return m;
        }
    }
}
