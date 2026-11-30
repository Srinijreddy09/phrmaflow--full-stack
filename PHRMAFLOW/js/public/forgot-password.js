import { apiPost } from "../shared/api-client.js";

const recovery = document.getElementById("recovery");
const recoveryMessage = document.getElementById("recoveryMessage");

renderEmailStep();

function renderEmailStep() {
  recovery.innerHTML = `
    <div class="form-group"><label class="required" for="recoveryEmail">Registered Email</label>
      <input class="form-control" id="recoveryEmail" type="email" autocomplete="email"></div>
    <div class="actions"><a class="btn" href="login.html">Back</a>
      <button class="btn btn-primary" id="continueButton" type="button">Continue</button></div>`;
  document.getElementById("continueButton").addEventListener("click", async event => {
    const button = event.currentTarget;
    const email = document.getElementById("recoveryEmail").value.trim();
    recoveryMessage.replaceChildren();
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      showMessage("Enter a valid email address.", "error");
      return;
    }

    button.disabled = true;
    try {
      const result = await apiPost("/auth/password-reset", { email });
      if (!result.developmentToken) {
        recovery.innerHTML = '<div class="notice success">If the account exists, password recovery instructions will be sent.</div><a class="btn btn-primary" href="login.html">Return to Login</a>';
        return;
      }
      renderPasswordStep(result.developmentToken);
    } catch (error) {
      showMessage(error.message, "error");
    } finally {
      button.disabled = false;
    }
  });
}

function renderPasswordStep(token) {
  recovery.innerHTML = `
    <p class="notice">Development reset token: <code id="resetToken"></code></p>
    <div class="form-group"><label class="required" for="newPassword">New Password</label>
      <input class="form-control" id="newPassword" type="password" autocomplete="new-password"></div>
    <div class="form-group"><label class="required" for="confirmPassword">Confirm New Password</label>
      <input class="form-control" id="confirmPassword" type="password" autocomplete="new-password"></div>
    <div class="actions"><a class="btn" href="login.html">Cancel</a>
      <button class="btn btn-primary" id="resetButton" type="button">Reset Password</button></div>`;
  document.getElementById("resetToken").textContent = token;
  document.getElementById("resetButton").addEventListener("click", async event => {
    const button = event.currentTarget;
    const password = document.getElementById("newPassword").value;
    const confirmation = document.getElementById("confirmPassword").value;
    if (password.length < 8 || password !== confirmation) {
      showMessage("Enter matching passwords with at least 8 characters.", "error");
      return;
    }

    button.disabled = true;
    try {
      await apiPost("/auth/password-reset/complete", { token, newPassword: password });
      recovery.innerHTML = '<div class="notice success">Password reset successfully.</div><a class="btn btn-primary" href="login.html">Return to Login</a>';
      recoveryMessage.replaceChildren();
    } catch (error) {
      showMessage(error.message, "error");
    } finally {
      button.disabled = false;
    }
  });
}

function showMessage(message, type) {
  const notice = document.createElement("div");
  notice.className = `notice ${type}`;
  notice.textContent = message;
  recoveryMessage.replaceChildren(notice);
}
