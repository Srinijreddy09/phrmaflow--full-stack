import { initRequester } from "./requester-common.js";
import { apiGet, apiPost, apiPut } from "../shared/api-client.js";
import { setSession } from "../shared/storage.js";
import { validators } from "../shared/validation.js";

const session = initRequester();
let laboratory = null;
if (session) loadProfile();

document.querySelectorAll("[data-tab]").forEach(tab => tab.addEventListener("click", () => {
  document.querySelectorAll("[data-tab]").forEach(item => item.classList.toggle("active", item === tab));
  const account = tab.dataset.tab === "account";
  accountForm.classList.toggle("hidden", !account);
  passwordForm.classList.toggle("hidden", account);
  settingsTitle.textContent = account ? "Profile & Settings" : "Change Password";
}));

accountForm.addEventListener("submit", async event => {
  event.preventDefault();
  accountMessage.replaceChildren();
  if (!validators.name(contactName.value)) {
    show(accountMessage, "Enter a valid Contact Person Name.", "error");
    return;
  }
  if (!validators.mobile(mobile.value)) {
    show(accountMessage, "Enter a valid mobile number.", "error");
    return;
  }

  try {
    const updated = await apiPut("/auth/me", { fullName: contactName.value.trim() });
    laboratory = await apiPut("/laboratories/me", {
      ...laboratory,
      phoneNumber: mobile.value.trim()
    });
    setSession({ ...session, name: updated.fullName, fullName: updated.fullName });
    show(accountMessage, "Account details updated successfully.", "success");
  } catch (error) {
    show(accountMessage, error.message, "error");
  }
});

passwordForm.addEventListener("submit", async event => {
  event.preventDefault();
  passwordMessage.replaceChildren();
  if (!validators.password(newPassword.value)) {
    show(passwordMessage, "New Password does not meet the password rule.", "error");
    return;
  }
  if (newPassword.value !== confirmPassword.value) {
    show(passwordMessage, "Passwords do not match.", "error");
    return;
  }
  try {
    await apiPost("/auth/change-password", {
      currentPassword: currentPassword.value,
      newPassword: newPassword.value
    });
    passwordForm.reset();
    show(passwordMessage, "Password changed successfully.", "success");
  } catch (error) {
    show(passwordMessage, error.message, "error");
  }
});

async function loadProfile() {
  try {
    const [user, lab] = await Promise.all([apiGet("/auth/me"), apiGet("/laboratories/me")]);
    laboratory = lab;
    contactName.value = user.fullName;
    mobile.value = lab.phoneNumber || "";
    email.value = user.email;
  } catch (error) {
    show(accountMessage, error.message, "error");
  }
}

function show(target, message, type) {
  const notice = document.createElement("div");
  notice.className = `notice ${type}`;
  notice.textContent = message;
  target.replaceChildren(notice);
}
