import { apiDownload, apiUpload } from "./api-client.js";

export async function saveEquipmentImage(equipmentId, file) {
  const form = new FormData();
  form.append("file", file);
  return apiUpload(`/equipment/${encodeURIComponent(equipmentId)}/image`, form, "PUT");
}

export async function getEquipmentImage(equipmentId) {
  try {
    const download = await apiDownload(`/equipment/${encodeURIComponent(equipmentId)}/image`);
    return { data: await download.blob.arrayBuffer(), type: download.blob.type };
  } catch (error) {
    if (error.status === 404) return null;
    throw error;
  }
}

export function imageUrl(record) {
  return record?.data ? URL.createObjectURL(new Blob([record.data], { type: record.type })) : null;
}
