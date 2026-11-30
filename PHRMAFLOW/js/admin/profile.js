import { initializePage } from "../shared/app.js";
import { apiGet, apiPost, apiPut } from "../shared/api-client.js";
import { setSession } from "../shared/storage.js";
import { validators } from "../shared/validation.js";

const session = initializePage("ADMIN");
if (session) loadProfile();

togglePasswordSection.addEventListener("click", () => {
  passwordSection.classList.toggle("hidden");
  togglePasswordSection.textContent = passwordSection.classList.contains("hidden")
    ? "Change Password"
    : "Hide Password Fields";
});

profileForm.addEventListener("submit", async event => {
  event.preventDefault();
  profileMessage.replaceChildren();
  passwordMessage.replaceChildren();
  if (!validators.name(adminName.value)) {
    show(profileMessage, "Enter a valid Admin Name.", "error");
    return;
  }
  if (!passwordSection.classList.contains("hidden")) {
    if (!validators.password(newPassword.value)) {
      show(passwordMessage, "New password must include uppercase, lowercase, a number, a special character, and at least 8 characters.", "error");
      return;
    }
    if (newPassword.value !== confirmPassword.value) {
      show(passwordMessage, "New Password and Confirm Password do not match.", "error");
      return;
    }
  }

  const submit = profileForm.querySelector('[type="submit"]');
  submit.disabled = true;
  try {
    if (!passwordSection.classList.contains("hidden")) {
      await apiPost("/auth/change-password", {
        currentPassword: currentPassword.value,
        newPassword: newPassword.value
      });
    }
    const updated = await apiPut("/auth/me", { fullName: adminName.value.trim() });
    setSession({ ...session, name: updated.fullName, fullName: updated.fullName });
    document.querySelectorAll("[data-user-name]").forEach(element => {
      element.textContent = updated.fullName;
    });
    profileForm.reset();
    passwordSection.classList.add("hidden");
    show(profileMessage, "Profile settings updated successfully.", "success");
  } catch (error) {
    show(passwordSection.classList.contains("hidden") ? profileMessage : passwordMessage, error.message, "error");
  } finally {
    submit.disabled = false;
  }
});

async function loadProfile() {
  try {
    const admin = await apiGet("/auth/me");
    adminId.value = admin.id;
    adminName.value = admin.fullName;
    adminEmail.value = admin.email;
    adminEmail.readOnly = true;
    adminMobile.disabled = true;
  } catch (error) {
    show(profileMessage, error.message, "error");
  }
}

function show(target, message, type) {
  const notice = document.createElement("div");
  notice.className = `notice ${type}`;
  notice.textContent = message;
  target.replaceChildren(notice);
}
