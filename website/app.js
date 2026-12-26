// Version History
const versions = [
  {
    version: "22.12.26",
    date: "Bản hiện tại",
    title: "Bản Hoàn Thiện Toàn Diện",
    notes: "Paint nổi OLED, 3 nút gọn (Kế hoạch • Xem lịch • Thở sâu), Lịch Google Calendar, Kế hoạch 10 năm, Pomodoro chuông Nhật, Kho nhạc Offline Spotify (Lặp/Trộn chuẩn + nhớ đúng giây), 11 Game (Pause + Asteroid/Cờ Vua/Cờ Tướng AI), AI giả lập vai, Học ngôn ngữ theo tuổi, Chống trộm Camera AI 3×3 bù sáng đồng hướng, Quét Virus SHA-256 + Cách ly, Vault AES-256+HMAC xoay vòng .bak1-.bak3, Quản trị đa Dev & Quick Command Palette."
  },
  {
    version: "4.0.0",
    date: "Thế hệ 4",
    title: "Kho nhạc Offline OLED",
    notes: "Tích hợp tìm/tải nhạc thẳng về máy, Kho nhạc Offline nghe không cần mạng & hệ thống tự động nhắc thói quen sức khỏe."
  },
  {
    version: "3.0.0",
    date: "Thế hệ 3",
    title: "Đa ngôn ngữ & AI Chat",
    notes: "224 giọng nữ nhúng sẵn (8 ngôn ngữ), Chat Gemini AI đa phương tiện (ảnh/video/PDF/mic), Camera AI Meet-style, QR Decoder offline & Pomodoro Pro."
  },
  {
    version: "2.5.0",
    date: "Thế hệ 2",
    title: "Người Bạn Đồng Hành RPG",
    notes: "7 Boss theo ngày trong tuần, 365 Hào quang, nhiệm vụ thực tế, cửa hàng 8 ô & kho 100 ảnh động vật dễ thương."
  },
  {
    version: "1.0.0",
    date: "Khởi đầu",
    title: "Khởi đầu RoboGuard OLED",
    notes: "Màn hình OLED vector biểu cảm, quét URL/OCR cơ bản và phát giọng nói cảnh báo Windows."
  }
];

const list = document.getElementById("version-list");
versions.forEach(v => {
  const el = document.createElement("div");
  el.className = "ver-item";
  el.innerHTML = `<div class="ver-head"><strong>v${v.version} — ${v.title}</strong><span class="ver-date">${v.date}</span></div><p>${v.notes}</p>`;
  list.appendChild(el);
});

// Interactive OLED Face Demo
const moods = [
  { id: "guard", text: "Đang canh gác tập trung • 0% lag máy!" },
  { id: "happy", text: "Hôm nay bạn làm tốt lắm! Cố lên nha ♥" },
  { id: "sleep", text: "Nghỉ mắt 20 giây và hít thở sâu nhé..." },
  { id: "alert", text: "Đã chặn tab xao nhãng — quay lại mục tiêu thôi!" }
];
let moodIdx = 0;
const oledFrame = document.getElementById("oledFrame");
const oledCaption = document.getElementById("oledCaption");
const eyeL = document.getElementById("eyeL");
const eyeR = document.getElementById("eyeR");
const stage = document.getElementById("oledStage");

function setMood(id) {
  const m = moods.find(x => x.id === id) || moods[0];
  oledFrame.setAttribute("data-mood", m.id);
  oledCaption.textContent = m.text;
  moodIdx = moods.indexOf(m);
  document.querySelectorAll(".dock-btn").forEach(b => {
    b.classList.toggle("active", b.dataset.mood === m.id);
  });
}

oledFrame.addEventListener("click", () => {
  moodIdx = (moodIdx + 1) % moods.length;
  setMood(moods[moodIdx].id);
});

document.querySelectorAll(".dock-btn").forEach(btn => {
  btn.addEventListener("click", () => setMood(btn.dataset.mood));
});

stage.addEventListener("mousemove", e => {
  if (oledFrame.getAttribute("data-mood") !== "guard") {
    eyeL.style.transform = "";
    eyeR.style.transform = "";
    return;
  }
  const rect = oledFrame.getBoundingClientRect();
  const dx = Math.max(-1, Math.min(1, (e.clientX - (rect.left + rect.width / 2)) / 180));
  const dy = Math.max(-1, Math.min(1, (e.clientY - (rect.top + rect.height / 2)) / 140));
  eyeL.style.transform = `translate(${dx * 8}px, ${dy * 5}px)`;
  eyeR.style.transform = `translate(${dx * 8}px, ${dy * 5}px)`;
});

// Showcase Tabs
document.querySelectorAll(".tab-btn").forEach(btn => {
  btn.addEventListener("click", () => {
    document.querySelectorAll(".tab-btn").forEach(b => b.classList.remove("active"));
    document.querySelectorAll(".tab-panel").forEach(p => p.classList.remove("active"));
    btn.classList.add("active");
    document.getElementById("tab-" + btn.dataset.tab).classList.add("active");
  });
});

// Copy SHA-256
const copyBtn = document.getElementById("copyHashBtn");
const shaEl = document.getElementById("sha256Val");
const toast = document.getElementById("toast");
copyBtn.addEventListener("click", () => {
  navigator.clipboard.writeText(shaEl.textContent.trim()).then(() => {
    toast.classList.add("show");
    setTimeout(() => toast.classList.remove("show"), 2000);
  });
});
