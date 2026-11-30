import { apiDownload, apiUpload } from "./api-client.js";

export async function saveReport(bookingId, file, title, description = "") {
  const form = new FormData();
  form.append("BookingId", bookingId);
  form.append("Title", title);
  form.append("Description", description);
  form.append("File", file);
  return apiUpload("/reports", form);
}

export async function getReport(bookingId, reports) {
  return (reports || []).find(report => report.bookingId === bookingId) || null;
}

export async function reportUrl(reportId) {
  const download = await apiDownload(`/reports/${encodeURIComponent(reportId)}/file`);
  return URL.createObjectURL(download.blob);
}
