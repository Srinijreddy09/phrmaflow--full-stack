import { initProvider, toast } from "./provider-common.js";
import { apiGet, apiPut } from "../shared/api-client.js";
import { getRegistrationDocument, createDocumentUrl } from "../shared/document-storage.js";

initProvider();

const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, character => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
}[character]));

async function loadProfile() {
  const lab = await apiGet("/laboratories/me");
  const address = [lab.streetAddress, lab.city, lab.state, lab.postalCode].filter(Boolean).join(", ");
  const days = lab.workingDays || [];
  verifiedProfile.innerHTML = `<div class="verified-grid">
    <div class="form-group"><label>Laboratory Name</label><input class="form-control read-only" value="${escapeHtml(lab.name)}" readonly></div>
    <div class="form-group"><label>Verification Status</label><input class="form-control read-only" value="${escapeHtml(lab.status)}" readonly></div>
    <div class="form-group full"><label>Laboratory Address</label><textarea class="form-control read-only" readonly>${escapeHtml(address)}</textarea></div>
    <div class="form-group"><label>Licence / Registration Number</label><input class="form-control read-only" value="${escapeHtml(lab.licenceNumber)}" readonly></div>
    <div class="form-group"><label>Issuing Authority</label><input class="form-control read-only" value="${escapeHtml(lab.issuingAuthority)}" readonly></div>
    <div class="form-group"><label>Issue Date</label><input class="form-control read-only" value="${escapeHtml(lab.licenceIssuedOn || "-")}" readonly></div>
    <div class="form-group"><label>Expiry Date</label><input class="form-control read-only" value="${escapeHtml(lab.licenceExpiresOn || "Not specified")}" readonly></div>
  </div>`;
  description.value = lab.description || "";
  workingDays.value = days.join(", ");
  openingTime.value = String(lab.openingTime || "09:00").slice(0, 5);
  closingTime.value = String(lab.closingTime || "18:00").slice(0, 5);

  const registrationDocument = await getRegistrationDocument();
  if (!registrationDocument) {
    documentDetails.innerHTML = '<div class="notice">Registration document is unavailable.</div>';
    return;
  }
  documentDetails.innerHTML = `<div class="document-line"><div><strong>${escapeHtml(registrationDocument.originalFilename)}</strong><p class="muted">Verified by Admin</p></div>
    <div><button class="btn btn-small" id="previewRegistrationDocument" type="button">Preview</button>
    <button class="btn btn-small" id="downloadRegistrationDocument" type="button">Download</button></div></div>`;
  async function openDocument(download) {
    const url = await createDocumentUrl(registrationDocument);
    if (!url) return;
    if (download) {
      const link = document.createElement("a");
      link.href = url;
      link.download = registrationDocument.originalFilename;
      link.click();
    } else {
      window.open(url, "_blank", "noopener");
    }
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
  }
  documentDetails.querySelector("#previewRegistrationDocument").onclick = () => openDocument(false);
  documentDetails.querySelector("#downloadRegistrationDocument").onclick = () => openDocument(true);
}

laboratoryForm.addEventListener("submit", async event => {
  event.preventDefault();
  if (description.value.trim().length < 20) {
    toast.error("Description must contain at least 20 characters.");
    return;
  }
  if (closingTime.value <= openingTime.value) {
    toast.error("Closing Time must be later than Opening Time.");
    return;
  }
  try {
    const current = await apiGet("/laboratories/me");
    await apiPut("/laboratories/me", {
      name: current.name,
      description: description.value.trim(),
      phoneNumber: current.phoneNumber,
      workingDays: workingDays.value.split(",").map(value => value.trim()).filter(Boolean),
      openingTime: openingTime.value,
      closingTime: closingTime.value
    });
    toast.success("Laboratory profile updated successfully.");
  } catch (error) {
    toast.error(error.message || "Unable to update laboratory profile.");
  }
});

loadProfile().catch(error => {
  console.error("Unable to load provider laboratory profile.", error);
  toast.error(error.message || "Unable to load laboratory profile.");
});
