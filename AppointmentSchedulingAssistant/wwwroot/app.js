const form = document.querySelector("#chatForm");
const input = document.querySelector("#messageInput");
const sendButton = document.querySelector("#sendButton");
const messages = document.querySelector("#messages");
const newChatButton = document.querySelector("#newChatButton");

const sessionKey = "appointmentSchedulingAssistant.sessionId";
let sessionId = localStorage.getItem(sessionKey) || crypto.randomUUID();
localStorage.setItem(sessionKey, sessionId);

function appendMessage(role, content) {
  const article = document.createElement("article");
  article.className = `message ${role}`;

  const bubble = document.createElement("div");
  bubble.className = "bubble";
  bubble.textContent = content;

  article.appendChild(bubble);
  messages.appendChild(article);
  messages.scrollTop = messages.scrollHeight;

  return article;
}

function appendPendingMessage() {
  const article = document.createElement("article");
  article.className = "message assistant pending";

  const bubble = document.createElement("div");
  bubble.className = "bubble";
  bubble.setAttribute("aria-label", "Assistant is typing");

  for (let index = 0; index < 3; index += 1) {
    const dot = document.createElement("span");
    dot.className = "typing-dot";
    bubble.appendChild(dot);
  }

  article.appendChild(bubble);
  messages.appendChild(article);
  messages.scrollTop = messages.scrollHeight;

  return article;
}

async function sendMessage(message) {
  const response = await fetch("/chat", {
    method: "POST",
    headers: {
      "Content-Type": "application/json"
    },
    body: JSON.stringify({
      sessionId,
      message
    })
  });

  const payload = await response.json().catch(() => ({}));

  if (!response.ok) {
    const details = payload.details ? `\n\n${payload.details}` : "";
    throw new Error(`${payload.error || "The assistant could not respond."}${details}`);
  }

  if (payload.sessionId) {
    sessionId = payload.sessionId;
    localStorage.setItem(sessionKey, sessionId);
  }

  return payload.reply || "";
}

form.addEventListener("submit", async (event) => {
  event.preventDefault();

  const message = input.value.trim();
  if (!message) {
    return;
  }

  appendMessage("user", message);
  input.value = "";
  input.focus();
  sendButton.disabled = true;
  const pending = appendPendingMessage();

  try {
    const reply = await sendMessage(message);
    pending.remove();
    appendMessage("assistant", reply);
  } catch (error) {
    pending.remove();
    appendMessage("error", error.message);
  } finally {
    sendButton.disabled = false;
  }
});

input.addEventListener("keydown", (event) => {
  if (event.key === "Enter" && !event.shiftKey) {
    event.preventDefault();
    form.requestSubmit();
  }
});

newChatButton.addEventListener("click", () => {
  sessionId = crypto.randomUUID();
  localStorage.setItem(sessionKey, sessionId);
  messages.innerHTML = "";
  appendMessage("assistant", "Tell me what appointment you need and when you would like to come in.");
  input.focus();
});
