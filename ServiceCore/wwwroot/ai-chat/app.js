/* ========================================
   HELPORA AI STUDIO Ã¢â‚¬â€ App Logic (NVIDIA FLUX)
   ======================================== */

'use strict';

// Ã¢â€â‚¬Ã¢â€â‚¬ State Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
const state = {
  apiKey: '',
  mode: 'auto',
  settings: {
    width: 1024,
    height: 1024,
    steps: 50,
    cfgScale: 5,
  },
  generating: false,
  messages: [],
  viewerImages: [],
  viewerIndex: 0,
};

// Ã¢â€â‚¬Ã¢â€â‚¬ DOM References Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
const $ = id => document.getElementById(id);
const sidebar          = document.querySelector('.sidebar');
const sidebarToggle    = $('sidebarToggle');
const mobMenuBtn       = $('mobMenuBtn');
const newChatBtn       = $('newChatBtn');
const promptInput      = $('promptInput');
const generateBtn      = $('generateBtn');
const messagesContainer= $('messagesContainer');
const welcomeState     = $('welcomeState');
const charCount        = $('charCount');
const apiKeyInput      = $('apiKeyInput');
const toggleApiKey     = $('toggleApiKey');
const apiStatus        = $('apiStatus');
const clearChatBtn     = $('clearChatBtn');
const imageViewer      = $('imageViewer');
const viewerImg        = $('viewerImg');
const viewerClose      = $('viewerClose');
const viewerBackdrop   = $('viewerBackdrop');
const viewerPrev       = $('viewerPrev');
const viewerNext       = $('viewerNext');
const viewerDownload   = $('viewerDownload');
const viewerCaption    = $('viewerCaption');
const imgCount         = $('imgCount');
const countVal         = $('countVal');
const imgSize          = $('imgSize');
const chatTitle        = $('chatTitle');
const chatSubtitle     = $('chatSubtitle');
const toastContainer   = $('toastContainer');
// History panel
const historyPanel     = $('historyPanel');
const historyList      = $('historyList');
const historyEmpty     = $('historyEmpty');
const historyClose     = $('historyClose');
const historyToggleBtn = $('historyToggleBtn');
const clearHistoryBtn  = $('clearHistoryBtn');
// Upload
const imageUploadBtn   = $('imageUploadBtn');
const imageUploadInput = $('imageUploadInput');
const uploadPreviewBar = $('uploadPreviewBar');
const uploadThumbWrap  = $('uploadThumbWrap');
const uploadThumbImg   = $('uploadThumbImg');
const uploadThumbRemove= $('uploadThumbRemove');
const uploadInfo       = $('uploadInfo');
const uploadClearBtn   = $('uploadClearBtn');

// Upload state (new file picked in the bar; cleared after send)
const uploadState = { base64: null, mimeType: null, fileName: null };

// Persistent edit session: each Kontext edit uses the latest result as input
const editCanvas = { current: null, original: null };

const RESET_EDIT_PATTERN =
  /\b(reset image|start over|revert to original|use the original image again)\b/i;
const NEW_IMAGE_PATTERN =
  /\b(new image|new picture|new scene|start over with|completely different|generate (a|an|the)?\s*new|create (a|an|the)?\s*new|make (a|an|the)?\s*new)\b/i;
const IMAGE_GENERATION_PATTERN =
  /\b(generate|create|make|draw|design|render|imagine|paint|illustrate|produce)\b.*\b(image|picture|photo|portrait|logo|icon|illustration|art|poster|scene|wallpaper|banner|avatar)\b|\b(image|picture|photo|portrait|logo|icon|illustration|art|poster|scene|wallpaper|banner|avatar)\b.*\b(generate|create|make|draw|design|render|paint|illustrate)\b|\b(image|picture|photo|portrait|illustration|poster|wallpaper|avatar)\s+of\b|\b(draw|paint|illustrate|render)\s+(me\s+)?(a|an|the)?\b/i;
const EDIT_INTENT_PATTERN =
  /\b(edit|change|modify|replace|remove|delete|add|insert|move|resize|recolor|turn into|convert|background|clothes|hair|face|lighting|brighter|darker|realistic|cinematic|older|younger|fix|correct|improve|enhance|retouch|restore|same image|this image|the image|previous image|last image|keep everything else|make it|make this)\b/i;

function applySelectedImageSize() {
  const selected = imgSize?.value || '1024x1024';
  const match = /^(\d+)x(\d+)$/i.exec(selected);
  if (!match) {
    state.settings.width = 1024;
    state.settings.height = 1024;
    return;
  }
  state.settings.width = parseInt(match[1], 10);
  state.settings.height = parseInt(match[2], 10);
}

function parseDataUrl(dataUrl) {
  if (!dataUrl || typeof dataUrl !== 'string') return null;
  const comma = dataUrl.indexOf(',');
  if (comma < 0) return null;
  const header = dataUrl.slice(0, comma);
  const base64 = dataUrl.slice(comma + 1);
  const mimeMatch = /^data:([^;]+)/i.exec(header);
  return {
    mimeType: mimeMatch ? mimeMatch[1] : 'image/png',
    base64,
  };
}

function isResetEditInstruction(text) {
  return RESET_EDIT_PATTERN.test(text);
}

function isExplicitNewImageRequest(text) {
  return NEW_IMAGE_PATTERN.test(text);
}

function isImageEditInstruction(text) {
  return EDIT_INTENT_PATTERN.test(text);
}

function isImageGenerationInstruction(text) {
  return IMAGE_GENERATION_PATTERN.test(text);
}

function resetEditCanvas() {
  editCanvas.current = null;
  editCanvas.original = null;
  clearUploadAttachmentOnly();
}

// Ã¢â€â‚¬Ã¢â€â‚¬ Init Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
function init() {
  unregisterLegacyServiceWorkers();
  applySelectedImageSize();
  bindSidebarControls();
  bindSettingsControls();
  bindInputControls();
  bindViewerControls();
  bindExamplePrompts();
  loadApiKey();
  autoResizeTextarea();
  bindHistoryPanel();
  bindImageUpload();
  renderHistory();
  updateHeaderForMode();
}

function unregisterLegacyServiceWorkers() {
  if (!('serviceWorker' in navigator)) return;

  navigator.serviceWorker.getRegistrations()
    .then(registrations => registrations.forEach(registration => registration.unregister()))
    .catch(() => {});
}

// Ã¢â€â‚¬Ã¢â€â‚¬ Sidebar Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
function bindSidebarControls() {
  sidebarToggle.addEventListener('click', toggleSidebar);
  mobMenuBtn.addEventListener('click', () => sidebar.classList.toggle('open'));
  newChatBtn.addEventListener('click', startNewSession);

  // Close sidebar on outside click (mobile)
  document.addEventListener('click', e => {
    if (window.innerWidth <= 768 &&
        sidebar.classList.contains('open') &&
        !sidebar.contains(e.target) &&
        e.target !== mobMenuBtn) {
      sidebar.classList.remove('open');
    }
  });

  // Mode pills
  document.querySelectorAll('.mode-pill').forEach(btn => {
    btn.addEventListener('click', () => {
      if (btn.dataset.mode === 'video') {
        showToast('Video generation coming soon! Stay tuned.', 'info');
        return;
      }
      document.querySelectorAll('.mode-pill').forEach(b => b.classList.remove('active'));
      btn.classList.add('active');
      state.mode = btn.dataset.mode;
      updateHeaderForMode();
      // Auto-open file picker when switching to Edit mode
      if (btn.dataset.mode === 'edit' && !uploadState.base64) {
        imageUploadInput.click();
      }
    });
  });
}

function toggleSidebar() {
  if (window.innerWidth <= 768) {
    sidebar.classList.toggle('open');
  } else {
    sidebar.classList.toggle('collapsed');
  }
}

function updateHeaderForMode() {
  chatTitle.textContent = 'SG AI Studio';
  chatSubtitle.textContent = 'Chat with Ollama. Generate and edit images with NVIDIA FLUX in the same conversation.';
  promptInput.placeholder = editCanvas.current
    ? 'Ask anything, or describe the next edit for the selected image...'
    : 'Ask anything, request an image, or upload an image and describe edits...';
  generateBtn.querySelector('.btn-text').textContent = 'Send';
}

// Ã¢â€â‚¬Ã¢â€â‚¬ Settings Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
function bindSettingsControls() {
  // Image size
  imgSize.addEventListener('change', () => {
    state.settings.size = imgSize.value;
    applySelectedImageSize();
  });

  // Count slider
  imgCount.addEventListener('input', () => {
    state.settings.count = parseInt(imgCount.value, 10);
    countVal.textContent = imgCount.value;
  });

  // Quality pills
  document.querySelectorAll('.quality-pill').forEach(btn => {
    btn.addEventListener('click', () => {
      document.querySelectorAll('.quality-pill').forEach(b => b.classList.remove('active'));
      btn.classList.add('active');
      state.settings.quality = btn.dataset.q;
    });
  });

  // Format pills
  document.querySelectorAll('.format-pill[data-f]').forEach(btn => {
    btn.addEventListener('click', () => {
      document.querySelectorAll('.format-pill[data-f]').forEach(b => b.classList.remove('active'));
      btn.classList.add('active');
      state.settings.format = btn.dataset.f;
    });
  });

  // Moderation pills
  document.querySelectorAll('.format-pill[data-m]').forEach(btn => {
    btn.addEventListener('click', () => {
      document.querySelectorAll('.format-pill[data-m]').forEach(b => b.classList.remove('active'));
      btn.classList.add('active');
      state.settings.moderation = btn.dataset.m;
    });
  });
}

// Ã¢â€â‚¬Ã¢â€â‚¬ API Key Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
function loadApiKey() {
  const saved = localStorage.getItem('nvidia_api_key');
  if (saved) {
    apiKeyInput.value = saved;
    state.apiKey = saved;
  } else {
    apiKeyInput.value = '';
  }
  updateApiStatus();
}

function updateApiStatus() {
  const key = apiKeyInput.value.trim();
  const dot  = apiStatus.querySelector('.status-dot');
  const span = apiStatus.querySelector('span');
  if (key.length > 8) {
    dot.classList.add('active');
    span.textContent = 'API Key Configured';
    state.apiKey = key;
  } else {
    dot.classList.add('active');
    span.textContent = 'Server API Proxy';
  }
}

apiKeyInput.addEventListener('input', () => {
  state.apiKey = apiKeyInput.value.trim();
  localStorage.setItem('nvidia_api_key', state.apiKey);
  updateApiStatus();
});

toggleApiKey.addEventListener('click', () => {
  const isPass = apiKeyInput.type === 'password';
  apiKeyInput.type = isPass ? 'text' : 'password';
  const eyeIcon = $('eyeIcon');
  eyeIcon.innerHTML = isPass
    ? `<path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19m-6.72-1.07a3 3 0 1 1-4.24-4.24"/><line x1="1" y1="1" x2="23" y2="23"/>`
    : `<path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"/><circle cx="12" cy="12" r="3"/>`;
});

// Ã¢â€â‚¬Ã¢â€â‚¬ Input Controls Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
function bindInputControls() {
  promptInput.addEventListener('input', () => {
    autoResizeTextarea();
    charCount.textContent = `${promptInput.value.length} / 32000`;
    charCount.style.color = promptInput.value.length > 30000 ? '#f43f5e' : '';
  });

  promptInput.addEventListener('keydown', e => {
    if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') {
      e.preventDefault();
      handleGenerate();
    }
  });

  generateBtn.addEventListener('click', handleGenerate);
  clearChatBtn.addEventListener('click', clearChat);
}

function autoResizeTextarea() {
  promptInput.style.height = 'auto';
  promptInput.style.height = Math.min(promptInput.scrollHeight, 180) + 'px';
}

function bindExamplePrompts() {
  document.querySelectorAll('.example-chip').forEach(chip => {
    chip.addEventListener('click', () => {
      promptInput.value = chip.dataset.prompt;
      promptInput.dispatchEvent(new Event('input'));
      promptInput.focus();
    });
  });
}

// Ã¢â€â‚¬Ã¢â€â‚¬ Clear Chat Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
function clearChat() {
  state.messages = [];
  messagesContainer.innerHTML = '';
  messagesContainer.appendChild(welcomeState);
  welcomeState.style.display = 'flex';
  resetEditCanvas();
  showToast('Chat cleared', 'info');
}

function startNewSession() {
  clearChat();
  if (window.innerWidth <= 768) sidebar.classList.remove('open');
}

// Ã¢â€â‚¬Ã¢â€â‚¬ Generation Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
async function handleGenerate() {
  const prompt = promptInput.value.trim();
  if (!prompt) {
    showToast('Please enter a message.', 'error');
    promptInput.focus();
    return;
  }

  if (state.generating) return;

  const userPrompt = prompt;
  promptInput.value = '';
  promptInput.style.height = 'auto';
  charCount.textContent = '0 / 32000';

  if (welcomeState.parentNode === messagesContainer) {
    welcomeState.style.display = 'none';
  }

  if (isResetEditInstruction(userPrompt)) {
    addUserMessage(userPrompt);
    if (editCanvas.original) {
      editCanvas.current = editCanvas.original;
      showEditCanvasPreview();
      addImageResultMessage('Restored original image as the active canvas.', [editCanvas.current]);
      showToast('Reverted to the original upload.', 'info');
    } else {
      showToast('No original image in this session.', 'error');
    }
    return;
  }

  let activeImagePayload = null;
  let userThumb = null;

  if (uploadState.base64) {
    activeImagePayload = `data:${uploadState.mimeType || 'image/png'};base64,${uploadState.base64}`;
    userThumb = activeImagePayload;
    editCanvas.original = userThumb;
    editCanvas.current = userThumb;
  } else if (editCanvas.current) {
    activeImagePayload = editCanvas.current;
    userThumb = editCanvas.current;
  }

  addUserMessage(userPrompt, uploadState.base64 ? userThumb : null);

  const thinkingEl = addThinkingMessage();
  state.generating = true;
  generateBtn.disabled = true;

  try {
    const textEl = thinkingEl.querySelector('.thinking-text');
    if (textEl) textEl.textContent = 'Ollama gpt-oss:120b orchestrating request...';

    const recentMessages = state.messages
      .filter(m => m.content)
      .slice(-10)
      .map(m => ({ role: m.role === 'assistant' ? 'assistant' : 'user', content: m.content }));

    const res = await fetch('/AIChat/Process', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        prompt: userPrompt,
        image: activeImagePayload,
        messages: recentMessages,
        height: state.settings.height || 1024,
        width: state.settings.width || 1024,
        cfgScale: state.settings.cfgScale || 5,
        steps: state.settings.steps || 50
      })
    });

    thinkingEl.closest('.message').remove();

    if (!res.ok) {
      let errMsg = `API Error ${res.status}`;
      try {
        const errJson = await res.json();
        errMsg = errJson.message || errJson.error || errMsg;
      } catch {}
      throw new Error(errMsg);
    }

    const data = await res.json();

    if (data.imageDataUrl) {
      const isEdit = data.intent === 'IMAGE_EDIT' || data.model === 'FLUX.1-Kontext-dev';
      addImageResultMessage(userPrompt, [data.imageDataUrl], isEdit);
      showToast(isEdit ? 'Image edited successfully!' : 'Image created successfully!', 'success');
      saveToHistory(userPrompt, data.imageDataUrl);

      editCanvas.current = data.imageDataUrl;
      if (!editCanvas.original) editCanvas.original = data.imageDataUrl;
      showEditCanvasPreview(isEdit ? 'Latest edited canvas — next edit applies to this image' : 'Generated canvas — edits will use this image');
      clearUploadAttachmentOnly();
    } else if (data.content) {
      addTextResultMessage(userPrompt, data.content);
    } else {
      addTextResultMessage(userPrompt, 'Request completed.');
    }

  } catch (err) {
    thinkingEl.closest('.message').remove();
    addErrorMessage(err.message || 'Request failed.');
    showToast(err.message || 'Request failed', 'error');
    console.error('[AI Orchestrator]', err);
  } finally {
    state.generating = false;
    generateBtn.disabled = false;
    promptInput.focus();
  }
}

// Ã¢â€â‚¬Ã¢â€â‚¬ NVIDIA FLUX API Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
async function chatWithOllama(prompt) {
  const recentMessages = state.messages
    .filter(m => m.content)
    .slice(-12)
    .map(m => ({ role: m.role === 'assistant' ? 'assistant' : 'user', content: m.content }));

  const res = await fetch('/AIChat/Chat', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ prompt, messages: recentMessages }),
  });

  if (!res.ok) {
    let errMsg = `API Error ${res.status}`;
    try {
      const errJson = await res.json();
      errMsg = errJson.detail || errJson.message || errJson.error || errMsg;
    } catch {}
    throw new Error(errMsg);
  }

  const data = await res.json();
  return data.message?.content || data.response || data.content || data.answer || 'No response returned from Ollama.';
}

async function generateImageNvidia(prompt, thinkingEl, imageBase64 = null, imageMime = 'image/png') {
  const textEl = thinkingEl?.querySelector('.thinking-text');
  if (textEl) textEl.textContent = imageBase64 ? 'Connecting to NVIDIA image editor...' : 'Connecting to NVIDIA FLUX...';

  const body = {
    prompt,
    height: state.settings.height || 1024,
    width: state.settings.width || 1024,
    cfgScale: state.settings.cfgScale || 5,
    samples: 1,
    seed: 0,
    steps: state.settings.steps || 50,
  };
  if (imageBase64) {
    body.image = `data:${imageMime || 'image/png'};base64,${imageBase64}`;
    body.mode = 'edit';
  }

  const res = await fetch('/AIChat/GenerateImage', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json'
    },
    body: JSON.stringify(body),
  });

  if (!res.ok) {
    let errMsg = `API Error ${res.status}`;
    try {
      const errJson = await res.json();
      errMsg = errJson.detail || errJson.message || errJson.error || errMsg;
    } catch {}
    if (res.status === 401) errMsg = 'Unauthorized - please check your NVIDIA API key.';
    if (res.status === 429) errMsg = 'Too many requests Ã¢â‚¬â€ please wait a moment.';
    throw new Error(errMsg);
  }

  if (textEl) textEl.textContent = 'Processing responseÃ¢â‚¬Â¦';

  const data = await res.json();

  const images = data.data || data.images || data.artifacts || (data.image ? [{ image: data.image }] : []);
  if (images.length === 0) throw new Error('No image returned from NVIDIA API');

  const image = images[0];
  const value = image.b64_json || image.base64 || image.image || image.url || image;
  if (!value) throw new Error('Invalid image data in response');

  return String(value).startsWith('data:') || String(value).startsWith('http')
    ? value
    : `data:image/png;base64,${value}`;
}

function sleep(ms) { return new Promise(r => setTimeout(r, ms)); }

// Ã¢â€â‚¬Ã¢â€â‚¬ Message Builders Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
function addUserMessage(prompt, imageUrl = null) {
  const msg = createElement('div', 'message user');
  const imgHtml = imageUrl
    ? `<div style="margin-bottom:6px;"><img src="${imageUrl}" alt="Attached" style="max-width:200px;border-radius:8px;border:2px solid var(--accent,#6366f1);" /></div>`
    : '';
  msg.innerHTML = `
    <div class="avatar avatar-user">U</div>
    <div class="message-content">
      <div class="message-bubble">${imgHtml}${escHtml(prompt)}</div>
      <div class="message-meta">${formatTime(new Date())}</div>
    </div>`;
  messagesContainer.appendChild(msg);
  scrollToBottom();
  state.messages.push({ role: 'user', content: prompt });
}

function addThinkingMessage() {
  const msg = createElement('div', 'message');
  msg.innerHTML = `
    <div class="avatar avatar-ai">
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
        <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/>
      </svg>
    </div>
    <div class="message-content">
      <div class="thinking-bubble">
        <div class="thinking-dots">
          <div class="thinking-dot"></div>
          <div class="thinking-dot"></div>
          <div class="thinking-dot"></div>
        </div>
        <div>
          <p class="thinking-text">Connecting to APIÃ¢â‚¬Â¦</p>
          <div class="progress-wrap"><div class="progress-bar"></div></div>
        </div>
      </div>
    </div>`;
  messagesContainer.appendChild(msg);
  scrollToBottom();
  return msg.querySelector('.thinking-bubble');
}

function addImageResultMessage(prompt, urls, isEdit = false) {
  const msg = createElement('div', 'message');
  const ts = formatTime(new Date());
  const modelLabel = isEdit ? 'NVIDIA FLUX Kontext' : 'NVIDIA FLUX';

  // Build images grid
  const imagesHtml = urls.map((url, i) => `
    <div class="generated-image-wrap" data-url="${url}" data-index="${i}">
      <img src="${url}" alt="Generated image ${i + 1}" loading="lazy"
           onerror="this.style.display='none';this.nextElementSibling.style.display='flex';" />
      <div class="image-overlay">
        <button class="image-action-btn view-btn" data-url="${url}" data-index="${i}">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"/><circle cx="12" cy="12" r="3"/></svg>
          View
        </button>
        <a class="image-action-btn" href="${url}" download="nvidia-flux-image-${i + 1}.png" target="_blank"
           rel="noopener noreferrer">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/></svg>
          Save
        </a>
        <button class="image-action-btn edit-btn" data-url="${url}">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 20h9"/><path d="M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4Z"/></svg>
          Edit
        </button>
      </div>
    </div>
  `).join('');

  msg.innerHTML = `
    <div class="avatar avatar-ai">
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
        <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/>
      </svg>
    </div>
    <div class="message-content" style="max-width:100%;">
      <div class="message-bubble" style="background:var(--bg-card);border:1px solid var(--border);">
        <strong style="color:var(--accent-light);font-size:0.82rem;">
          ${isEdit ? 'Edited' : `Generated ${urls.length} image${urls.length > 1 ? 's' : ''}`} - ${state.settings.width}x${state.settings.height} - ${modelLabel}
        </strong>
        <div class="generated-images" style="margin-top:12px;">${imagesHtml}</div>
      </div>
      <div class="message-meta">${ts} - Powered by ${modelLabel}</div>
    </div>`;

  messagesContainer.appendChild(msg);

  // Bind viewer opens
  state.viewerImages = urls;
  msg.querySelectorAll('.view-btn').forEach(btn => {
    btn.addEventListener('click', e => {
      e.stopPropagation();
      openViewer(parseInt(btn.dataset.index, 10));
    });
  });

  msg.querySelectorAll('.edit-btn').forEach(btn => {
    btn.addEventListener('click', e => {
      e.stopPropagation();
      editCanvas.current = btn.dataset.url;
      if (!editCanvas.original) editCanvas.original = btn.dataset.url;
      showEditCanvasPreview('Selected image - next instruction applies to this image');
      updateHeaderForMode();
      promptInput.focus();
      showToast('Image selected for editing.', 'info');
    });
  });

  // Clicking image opens viewer too
  msg.querySelectorAll('.generated-image-wrap').forEach(wrap => {
    wrap.addEventListener('click', () => {
      openViewer(parseInt(wrap.dataset.index, 10));
    });
  });

  scrollToBottom();
  state.messages.push({ role: 'assistant', urls, prompt });
}

function addTextResultMessage(prompt, answer) {
  const msg = createElement('div', 'message');
  const ts = formatTime(new Date());
  msg.innerHTML = `
    <div class="avatar avatar-ai">
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
        <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/>
      </svg>
    </div>
    <div class="message-content">
      <div class="message-bubble" style="white-space:pre-wrap;background:var(--bg-card);border:1px solid var(--border);">${escHtml(answer)}</div>
      <div class="message-meta">${ts} - Powered by Ollama</div>
    </div>`;
  messagesContainer.appendChild(msg);
  scrollToBottom();
  state.messages.push({ role: 'assistant', content: answer, prompt });
}

function addErrorMessage(errorText) {
  const msg = createElement('div', 'message');
  msg.innerHTML = `
    <div class="avatar avatar-ai">
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
        <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/>
      </svg>
    </div>
    <div class="message-content">
      <div class="error-bubble">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><line x1="12" y1="8" x2="12" y2="12"/><line x1="12" y1="16" x2="12.01" y2="16"/></svg>
        <div>
          <strong style="display:block;margin-bottom:4px;">Generation Failed</strong>
          ${escHtml(errorText)}
        </div>
      </div>
      <div class="message-meta">${formatTime(new Date())}</div>
    </div>`;
  messagesContainer.appendChild(msg);
  scrollToBottom();
}

// Ã¢â€â‚¬Ã¢â€â‚¬ Image Viewer Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
function bindViewerControls() {
  viewerClose.addEventListener('click', closeViewer);
  viewerBackdrop.addEventListener('click', closeViewer);
  viewerPrev.addEventListener('click', () => navigateViewer(-1));
  viewerNext.addEventListener('click', () => navigateViewer(1));

  document.addEventListener('keydown', e => {
    if (!imageViewer.classList.contains('open')) return;
    if (e.key === 'Escape') closeViewer();
    if (e.key === 'ArrowLeft') navigateViewer(-1);
    if (e.key === 'ArrowRight') navigateViewer(1);
  });
}

function openViewer(index) {
  if (!state.viewerImages.length) return;
  state.viewerIndex = index;
  updateViewerImage();
  imageViewer.classList.add('open');
  document.body.style.overflow = 'hidden';
  viewerPrev.style.display = state.viewerImages.length <= 1 ? 'none' : 'flex';
  viewerNext.style.display = state.viewerImages.length <= 1 ? 'none' : 'flex';
}

function closeViewer() {
  imageViewer.classList.remove('open');
  document.body.style.overflow = '';
}

function navigateViewer(dir) {
  const len = state.viewerImages.length;
  state.viewerIndex = (state.viewerIndex + dir + len) % len;
  updateViewerImage();
}

function updateViewerImage() {
  const url = state.viewerImages[state.viewerIndex];
  viewerImg.src = url;
  viewerImg.style.opacity = 0;
  viewerImg.onload = () => {
    viewerImg.style.transition = 'opacity 0.3s ease';
    viewerImg.style.opacity = 1;
  };
  viewerDownload.href = url;
  viewerDownload.download = `nvidia-flux-image-${Date.now()}.png`;
  viewerCaption.textContent = `Image ${state.viewerIndex + 1} of ${state.viewerImages.length}`;
}

// Ã¢â€â‚¬Ã¢â€â‚¬ Toast Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
function showToast(message, type = 'info', duration = 4000) {
  const icons = {
    success: `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="20 6 9 17 4 12"/></svg>`,
    error:   `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><line x1="12" y1="8" x2="12" y2="12"/><line x1="12" y1="16" x2="12.01" y2="16"/></svg>`,
    info:    `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><line x1="12" y1="16" x2="12" y2="12"/><line x1="12" y1="8" x2="12.01" y2="8"/></svg>`,
  };

  const toast = createElement('div', `toast ${type}`);
  toast.innerHTML = `${icons[type] || icons.info}<span>${escHtml(message)}</span>`;
  toastContainer.appendChild(toast);

  setTimeout(() => {
    toast.style.animation = 'slideOut 0.3s ease forwards';
    setTimeout(() => toast.remove(), 300);
  }, duration);
}

// Ã¢â€â‚¬Ã¢â€â‚¬ Utilities Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬
function createElement(tag, className = '') {
  const el = document.createElement(tag);
  if (className) el.className = className;
  return el;
}

function escHtml(str) {
  return str
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#039;')
    .replace(/\n/g, '<br>');
}

function formatTime(date) {
  return date.toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' });
}

function scrollToBottom() {
  requestAnimationFrame(() => {
    messagesContainer.scrollTop = messagesContainer.scrollHeight;
  });
}

// -- Image Upload ----------------------------------------------------------
function bindImageUpload() {
  if (!imageUploadBtn || !imageUploadInput) return;

  imageUploadBtn.addEventListener('click', () => imageUploadInput.click());

  imageUploadInput.addEventListener('change', () => {
    const file = imageUploadInput.files[0];
    if (!file) return;
    if (!file.type.startsWith('image/')) {
      showToast('Please select an image file (PNG, JPEG, WebP).', 'error');
      return;
    }
    const reader = new FileReader();
    reader.onload = (e) => {
      const dataUrl = e.target.result;
      const parts   = dataUrl.split(',');
      uploadState.base64   = parts[1];
      uploadState.mimeType = file.type;
      uploadState.fileName = file.name;
      editCanvas.original = dataUrl;
      editCanvas.current = dataUrl;

      showEditCanvasPreview(`${file.name} (${(file.size / 1024).toFixed(0)} KB) â€” new canvas`);
      promptInput.placeholder = 'Describe edits to apply to the uploaded image...';
      showToast('Image attached â€” describe your edits.', 'info');
    };
    reader.readAsDataURL(file);
    imageUploadInput.value = '';
  });

  if (uploadThumbRemove) uploadThumbRemove.addEventListener('click', resetEditCanvas);
  if (uploadClearBtn)    uploadClearBtn.addEventListener('click', resetEditCanvas);
}

function showEditCanvasPreview(infoText) {
  const src = editCanvas.current;
  if (!src) return;
  if (uploadThumbImg) uploadThumbImg.src = src;
  if (uploadThumbWrap) uploadThumbWrap.style.display = 'block';
  if (uploadInfo) {
    uploadInfo.textContent = infoText || 'Latest edit â€” next instruction applies to this image';
  }
  if (uploadPreviewBar) uploadPreviewBar.classList.add('visible');
  promptInput.placeholder = 'Describe the next edit (builds on the current image)\u2026';
}

function clearUploadAttachmentOnly() {
  uploadState.base64 = null;
  uploadState.mimeType = null;
  uploadState.fileName = null;
  imageUploadInput.value = '';
}

function clearUploadState() {
  resetEditCanvas();
  if (uploadThumbImg) uploadThumbImg.src = '';
  if (uploadThumbWrap) uploadThumbWrap.style.display = 'none';
  if (uploadPreviewBar) uploadPreviewBar.classList.remove('visible');
  promptInput.placeholder = 'Describe the image you want to generate\u2026';
}

// -- Chat History ----------------------------------------------------------
const HISTORY_KEY = 'sg_ai_chat_history';

function loadHistory() {
  try { return JSON.parse(localStorage.getItem(HISTORY_KEY) || '[]'); }
  catch { return []; }
}

function saveToHistory(prompt, imageDataUrl) {
  const history = loadHistory();
  const entry = {
    id:     Date.now(),
    prompt: prompt.slice(0, 80),
    thumb:  imageDataUrl,
    time:   new Date().toISOString(),
  };
  history.unshift(entry);
  if (history.length > 50) history.length = 50;
  try { localStorage.setItem(HISTORY_KEY, JSON.stringify(history)); }
  catch { /* quota exceeded â€” silently ignore */ }
  renderHistory();
}

function renderHistory() {
  if (!historyList) return;
  const history = loadHistory();
  // Remove old items
  historyList.querySelectorAll('.history-item').forEach(el => el.remove());
  if (history.length === 0) {
    if (historyEmpty) historyEmpty.style.display = 'block';
    return;
  }
  if (historyEmpty) historyEmpty.style.display = 'none';

  history.forEach(entry => {
    const item = createElement('div', 'history-item');
    const d    = new Date(entry.time);
    const safe = escHtml(entry.prompt);
    item.innerHTML = `
      <img class="history-item-thumb" src="${entry.thumb}" alt="" onerror="this.style.opacity=.3" />
      <div class="history-item-text">
        <div class="history-item-prompt">${safe}</div>
        <div class="history-item-time">${d.toLocaleDateString()} ${d.toLocaleTimeString([],{hour:'2-digit',minute:'2-digit'})}</div>
      </div>
      <button class="history-item-del" title="Remove" data-id="${entry.id}">\u00d7</button>`;

    // Click thumbnail to view in fullscreen
    item.addEventListener('click', (e) => {
      if (e.target.closest('.history-item-del')) return;
      state.viewerImages = [entry.thumb];
      state.viewerIndex  = 0;
      openViewer(0);
    });

    // Delete button
    item.querySelector('.history-item-del').addEventListener('click', (e) => {
      e.stopPropagation();
      const list = loadHistory().filter(h => h.id !== entry.id);
      localStorage.setItem(HISTORY_KEY, JSON.stringify(list));
      renderHistory();
    });

    historyList.appendChild(item);
  });
}

function bindHistoryPanel() {
  if (!historyToggleBtn) return;
  historyToggleBtn.addEventListener('click', () => {
    if (window.innerWidth <= 768) {
      historyPanel.classList.toggle('open');
    } else {
      historyPanel.classList.toggle('collapsed');
      const shell = document.getElementById('appShell');
      if (shell) shell.classList.toggle('has-history');
    }
  });
  if (historyClose) {
    historyClose.addEventListener('click', () => {
      historyPanel.classList.add('collapsed');
      historyPanel.classList.remove('open');
      const shell = document.getElementById('appShell');
      if (shell) shell.classList.remove('has-history');
    });
  }
  if (clearHistoryBtn) {
    clearHistoryBtn.addEventListener('click', () => {
      if (!confirm('Clear all chat history? This cannot be undone.')) return;
      localStorage.removeItem(HISTORY_KEY);
      renderHistory();
      showToast('History cleared', 'info');
    });
  }
}

// -- Start -----------------------------------------------------------------
document.addEventListener('DOMContentLoaded', init);
