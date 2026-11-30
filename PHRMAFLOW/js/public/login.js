import { apiPost, setAuthSession } from "../shared/api-client.js";
import { validators, clearErrors, setError } from "../shared/validation.js";
import { openOverlay, closeOverlay } from "../shared/modal.js";

const form = document.getElementById("loginForm");
const message = document.getElementById("message");

document.getElementById("togglePassword").addEventListener("click", event => {
  const button = event.currentTarget;
  const input = document.getElementById("password");
  const visible = input.type === "password";
  input.type = visible ? "text" : "password";
  button.classList.toggle("is-visible", visible);
  button.setAttribute("aria-pressed", String(visible));
  button.setAttribute("aria-label", visible ? "Hide password" : "Show password");
});

form.addEventListener("submit", async event => {
  event.preventDefault();
  clearErrors(form);
  message.replaceChildren();

  const email = document.getElementById("email").value.trim();
  const password = document.getElementById("password").value;
  if (!validators.email(email)) setError(form, "email", "Enter a valid email address.");
  if (!password) setError(form, "password", "Password is required.");
  if (!validators.email(email) || !password) return;

  const submit = form.querySelector('[type="submit"]');
  submit.disabled = true;
  try {
    const login = await apiPost("/auth/login", { email, password });
    setAuthSession(login);
    const route = {
      ADMIN: "../admin/dashboard.html",
      REQUESTER: "../requester/dashboard.html",
      PROVIDER: "../provider/dashboard.html"
    }[String(login.user.role).toUpperCase()];
    if (!route) throw new Error("The account has an unsupported role.");
    location.assign(route);
  } catch (error) {
    message.innerHTML = `<div class="login-error" role="alert">${escapeHtml(error.message)}</div>`;
  } finally {
    submit.disabled = false;
  }
});

document.getElementById("forgotPassword").addEventListener("click", () => {
  renderRecoveryEmail();
  openOverlay("recoveryOverlay");
});

function renderRecoveryEmail() {
  const body = document.getElementById("recoveryBody");
  document.getElementById("recoveryTitle").textContent = "Recover Password";
  body.innerHTML = `
    <p class="muted">Enter the email address for your account. In Development, the API returns a reset token.</p>
    <div class="form-group"><label class="required" for="recoveryEmail">Registered Email Address</label>
      <input class="form-control" id="recoveryEmail" type="email" autocomplete="email">
      <div class="field-error" id="recoveryError" role="alert"></div>
    </div>
    <div class="actions"><button class="btn" id="cancelRecovery" type="button">Cancel</button>
      <button class="btn btn-primary" id="continueRecovery" type="button">Continue</button></div>`;
  document.getElementById("cancelRecovery").addEventListener("click", () => closeOverlay("recoveryOverlay"));
  document.getElementById("continueRecovery").addEventListener("click", async event => {
    const button = event.currentTarget;
    const email = document.getElementById("recoveryEmail").value.trim();
    const error = document.getElementById("recoveryError");
    if (!validators.email(email)) {
      error.textContent = "Enter a valid email address.";
      return;
    }

    button.disabled = true;
    try {
      const result = await apiPost("/auth/password-reset", { email });
      if (!result.developmentToken) {
        body.innerHTML = '<p class="notice success">If the account exists, password recovery instructions will be sent.</p><div class="actions"><button class="btn btn-primary" id="closeRecovery" type="button">Close</button></div>';
        document.getElementById("closeRecovery").addEventListener("click", () => closeOverlay("recoveryOverlay"));
        return;
      }
      renderRecoveryReset(result.developmentToken);
    } catch (requestError) {
      error.textContent = requestError.message;
    } finally {
      button.disabled = false;
    }
  });
}

function renderRecoveryReset(token) {
  const body = document.getElementById("recoveryBody");
  document.getElementById("recoveryTitle").textContent = "Set a New Password";
  body.innerHTML = `
    <p class="notice">Development reset token: <code id="resetToken"></code></p>
    <div class="form-group"><label class="required" for="newPassword">New Password</label><input class="form-control" id="newPassword" type="password" autocomplete="new-password"></div>
    <div class="form-group"><label class="required" for="confirmPassword">Confirm New Password</label><input class="form-control" id="confirmPassword" type="password" autocomplete="new-password"></div>
    <div class="field-error" id="resetError" role="alert"></div>
    <div class="actions"><button class="btn" id="cancelReset" type="button">Cancel</button><button class="btn btn-primary" id="completeReset" type="button">Reset Password</button></div>`;
  document.getElementById("resetToken").textContent = token;
  document.getElementById("cancelReset").addEventListener("click", () => closeOverlay("recoveryOverlay"));
  document.getElementById("completeReset").addEventListener("click", async event => {
    const button = event.currentTarget;
    const newPassword = document.getElementById("newPassword").value;
    const confirmPassword = document.getElementById("confirmPassword").value;
    const error = document.getElementById("resetError");
    if (newPassword.length < 8 || newPassword !== confirmPassword) {
      error.textContent = "Enter matching passwords with at least 8 characters.";
      return;
    }
    button.disabled = true;
    try {
      await apiPost("/auth/password-reset/complete", { token, newPassword });
      body.innerHTML = '<p class="notice success">Password reset successfully. You can now sign in with the new password.</p><div class="actions"><button class="btn btn-primary" id="doneReset" type="button">Close</button></div>';
      document.getElementById("doneReset").addEventListener("click", () => closeOverlay("recoveryOverlay"));
    } catch (requestError) {
      error.textContent = requestError.message;
    } finally {
      button.disabled = false;
    }
  });
}

function escapeHtml(value) {
  return String(value ?? "").replace(/[&<>"']/g, character => ({
    "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
  })[character]);
}
