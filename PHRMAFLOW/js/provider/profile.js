import { initProvider, toast } from "./provider-common.js";
import { apiGet, apiPost, apiPut } from "../shared/api-client.js";
import { setSession } from "../shared/storage.js";
import { validators } from "../shared/validation.js";

const session = initProvider();
let laboratory = null;
if (session) loadProfile();

togglePassword.addEventListener("click", () => {
  passwordSection.classList.toggle("hidden");
  togglePassword.textContent = passwordSection.classList.contains("hidden")
    ? "Change Password"
    : "Hide Password Fields";
});

settingsForm.addEventListener("submit", async event => {
  event.preventDefault();
  settingsMessage.replaceChildren();
  if (!validators.name(contactName.value)) {
    toast.error("Enter a valid Contact Person Name.");
    return;
  }
  if (!validators.mobile(mobile.value)) {
    toast.error("Enter a valid mobile number.");
    return;
  }
  const changingPassword = !passwordSection.classList.contains("hidden");
  if (changingPassword) {
    if (!validators.password(newPassword.value)) {
      toast.error("New Password must include uppercase, lowercase, a number, a special character, and at least 8 characters.");
      return;
    }
    if (newPassword.value !== confirmPassword.value) {
      toast.error("New Password and Confirm Password do not match.");
      return;
    }
  }

  const submit = settingsForm.querySelector('[type="submit"]');
  submit.disabled = true;
  try {
    if (changingPassword) {
      await apiPost("/auth/change-password", {
        currentPassword: currentPassword.value,
        newPassword: newPassword.value
      });
    }
    const updatedUser = await apiPut("/auth/me", { fullName: contactName.value.trim() });
    const updatedLaboratory = await apiPut("/laboratories/me", {
      ...laboratory,
      phoneNumber: mobile.value.trim()
    });
    laboratory = updatedLaboratory;
    setSession({ ...session, name: updatedUser.fullName, fullName: updatedUser.fullName });
    document.querySelectorAll("[data-user-name]").forEach(element => {
      element.textContent = updatedUser.fullName;
    });
    settingsMessage.innerHTML = '<div class="notice success">Profile settings updated successfully.</div>';
    passwordSection.classList.add("hidden");
    settingsForm.reset();
    contactName.value = updatedUser.fullName;
    mobile.value = laboratory.phoneNumber;
  } catch (error) {
    toast.error(error.message);
  } finally {
    submit.disabled = false;
  }
});

async function loadProfile() {
  try {
    const [user, lab] = await Promise.all([apiGet("/auth/me"), apiGet("/laboratories/me")]);
    laboratory = lab;
    contactName.value = user.fullName;
    email.value = user.email;
    mobile.value = lab.phoneNumber || "";
  } catch (error) {
    toast.error(error.message);
  }
}
