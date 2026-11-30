import { initRequester } from "./requester-common.js";
import { apiGet, apiPut } from "../shared/api-client.js";
import { createDocumentUrl, getRegistrationDocument } from "../shared/document-storage.js";

initRequester();
const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, character => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
}[character]));

async function load() {
  const lab = await apiGet("/laboratories/me");
  const address = [lab.streetAddress, lab.city, lab.state, lab.postalCode].filter(Boolean).join(", ");
  profileFields.innerHTML = `<div class="form-grid">
    <div class="form-group"><label>Laboratory Name</label><input class="form-control read-only" value="${escapeHtml(lab.name)}" readonly></div>
    <div class="form-group"><label>Verification Status</label><input class="form-control read-only" value="${escapeHtml(lab.status)}" readonly></div>
    <div class="form-group full"><label>Registered Laboratory Address</label><textarea class="form-control read-only" readonly>${escapeHtml(address)}</textarea></div>
    <div class="form-group full"><label>Laboratory Description</label><textarea class="form-control" id="description">${escapeHtml(lab.description || "")}</textarea></div>
  </div><div class="licence-grid">
    <div class="licence-item"><strong>Licence Number</strong>${escapeHtml(lab.licenceNumber)}</div>
    <div class="licence-item"><strong>Issuing Authority</strong>${escapeHtml(lab.issuingAuthority)}</div>
    <div class="licence-item"><strong>Issue Date</strong>${escapeHtml(lab.licenceIssuedOn || "-")}</div>
    <div class="licence-item"><strong>Expiry Date</strong>${escapeHtml(lab.licenceExpiresOn || "Not specified")}</div>
  </div>`;
  const registrationDocument = await getRegistrationDocument();
  if (!registrationDocument) {
    documentDetails.innerHTML = '<div class="notice">Registration document is unavailable.</div>';
  } else {
    documentDetails.innerHTML = `<div class="document-line"><div><strong>Registration Document</strong><p>${escapeHtml(registrationDocument.originalFilename)}<br><small>Verified by Admin</small></p></div>
      <button class="btn btn-small" id="downloadRegistrationDocument" type="button">Download</button></div>`;
    documentDetails.querySelector("#downloadRegistrationDocument").onclick = async () => {
      const url = await createDocumentUrl(registrationDocument);
      if (!url) return;
      const link = document.createElement("a");
      link.href = url;
      link.download = registrationDocument.originalFilename;
      link.click();
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    };
  }
  laboratoryForm.onsubmit = async event => {
    event.preventDefault();
    const text = document.getElementById("description").value.trim();
    if (text.length < 20) {
      profileMessage.innerHTML = '<div class="notice error">Description must contain at least 20 characters.</div>';
      return;
    }
    try {
      await apiPut("/laboratories/me", {
        name: lab.name,
        description: text,
        phoneNumber: lab.phoneNumber,
        workingDays: lab.workingDays,
        openingTime: lab.openingTime,
        closingTime: lab.closingTime
      });
      profileMessage.innerHTML = '<div class="notice success">Laboratory profile updated successfully.</div>';
    } catch (error) {
      profileMessage.innerHTML = `<div class="notice error">${escapeHtml(error.message || "Unable to update laboratory profile.")}</div>`;
    }
  };
}

load().catch(error => {
  console.error("Unable to load requester laboratory profile.", error);
  profileMessage.innerHTML = `<div class="notice error">${escapeHtml(error.message || "Unable to load laboratory profile.")}</div>`;
});
