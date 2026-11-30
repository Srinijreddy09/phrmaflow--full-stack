import { apiDownload, apiGet } from "./api-client.js";

export async function getRegistrationDocument() {
  const documents = await apiGet("/registrations/mine/documents");
  return documents[0] || null;
}

export async function createDocumentUrl(document) {
  if (!document?.id) return null;
  const download = await apiDownload(
    `/registrations/mine/documents/${encodeURIComponent(document.id)}/file`
  );
  return URL.createObjectURL(download.blob);
}
