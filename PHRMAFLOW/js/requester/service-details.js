import { initRequester, todayAsLocalDate } from "./requester-common.js";
import { apiGet } from "../shared/api-client.js";
import { formatMoney } from "../shared/app.js";
import { getEquipmentImage, imageUrl } from "../shared/equipment-image-storage.js";

const session = initRequester();
const byId = id => document.getElementById(id);
const ui = {
  loading: byId("loadingState"),
  notFound: byId("notFoundState"),
  content: byId("detailsContent"),
  image: byId("equipmentImage"),
  imagePlaceholder: byId("equipmentImagePlaceholder"),
  visualName: byId("equipmentVisualName"),
  categoryBadge: byId("serviceCategoryBadge"),
  availabilityBadge: byId("availabilityBadge"),
  equipmentName: byId("equipmentName"),
  serviceName: byId("serviceName"),
  price: byId("servicePrice"),
  serviceDescription: byId("serviceDescription"),
  equipmentModel: byId("equipmentModel"),
  equipmentDescription: byId("equipmentDescription"),
  category: byId("serviceCategory"),
  turnaround: byId("serviceTurnaround"),
  sample: byId("serviceSample"),
  minimum: byId("serviceMinimum"),
  equipmentModelSpec: byId("equipmentModelSpec"),
  providerName: byId("providerName"),
  providerAddress: byId("providerAddress"),
  providerVerification: byId("providerVerification"),
  providerStars: byId("providerStars"),
  providerRating: byId("providerRating"),
  providerReviews: byId("providerReviews"),
  slotCount: byId("availableSlotCount"),
  chooseSlot: byId("viewAvailableSlots")
};

ui.image.addEventListener("error", () => {
  ui.image.classList.add("hidden");
  ui.imagePlaceholder.classList.remove("hidden");
  ui.visualName.textContent = "Equipment image could not be displayed";
}, { once: true });

function updateSidebarBrand() {
  const brand = document.querySelector(".requester-sidebar .brand");
  if (!brand) return;
  if (window.matchMedia("(min-width: 901px)").matches) {
    brand.setAttribute("role", "button");
    brand.setAttribute("tabindex", "0");
    return;
  }
  brand.removeAttribute("role");
  brand.removeAttribute("tabindex");
  brand.removeAttribute("aria-expanded");
  brand.setAttribute("aria-label", "PharmaFlow");
}

const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, character => ({
  "&": "&amp;",
  "<": "&lt;",
  ">": "&gt;",
  '"': "&quot;",
  "'": "&#39;"
}[character]));

function setNotFound() {
  ui.loading.classList.add("hidden");
  ui.content.classList.add("hidden");
  ui.notFound.classList.remove("hidden");
}

async function renderDetails() {
  const query = new URLSearchParams(location.search);
  const serviceId = query.get("id");
  if (!serviceId) {
    setNotFound();
    return;
  }

  const equipmentId = query.get("equipmentId");
  let service;
  let equipment;
  try {
    [service, equipment] = await Promise.all([
      apiGet(`/services/${encodeURIComponent(serviceId)}`),
      equipmentId
        ? apiGet(`/equipment/${encodeURIComponent(equipmentId)}`)
        : Promise.resolve(null)
    ]);
  } catch (error) {
    if (error.status === 404) {
      setNotFound();
      return;
    }
    throw error;
  }
  if (!service || !equipment || equipment.isDraft || equipment.status !== "ACTIVE") {
    setNotFound();
    return;
  }
  const provider = await apiGet(`/laboratories/${encodeURIComponent(equipment.laboratoryId)}`);
  if (!provider) {
    setNotFound();
    return;
  }

  const category = "Equipment";
  const today = todayAsLocalDate();
  const [slots, reviews] = await Promise.all([
    apiGet(`/availability?serviceId=${encodeURIComponent(service.id)}`),
    apiGet(`/ratings?laboratoryId=${encodeURIComponent(provider.id)}`)
  ]);
  const availableSlots = slots.filter(slot =>
    slot.status === "AVAILABLE" && slot.availableOn >= today
  );
  const rating = reviews.length
    ? reviews.reduce((total, item) => total + item.score, 0) / reviews.length
    : 0;
  const providerIsVerified = provider.status === "ACTIVE";
  const isAvailable = !equipment.draft &&
    equipment.status === "ACTIVE" &&
    service.status === "ACTIVE" &&
    providerIsVerified &&
    availableSlots.length > 0;
  const ratingValue = rating ? rating.toFixed(1) : "0.0";
  const filledStars = rating ? Math.max(0, Math.min(5, Math.round(rating))) : 0;

  ui.visualName.textContent = equipment.name || "Equipment";
  ui.categoryBadge.textContent = category;
  ui.availabilityBadge.textContent = isAvailable ? "Available for booking" : "Currently unavailable";
  ui.availabilityBadge.classList.toggle("service-detail-badge--unavailable", !isAvailable);
  ui.equipmentName.textContent = equipment.name || "Equipment";
  ui.serviceName.textContent = service.name || "Testing service";
  ui.price.textContent = formatMoney(Number(service.price) || 0);
  ui.serviceDescription.textContent = service.description || "No service protocol description provided.";
  ui.equipmentModel.textContent = `Model: ${equipment.model || "Not specified"}`;
  ui.equipmentDescription.textContent = equipment.description || "No equipment description provided.";
  ui.category.textContent = category;
  ui.turnaround.textContent = service.estimatedDuration || "Not specified";
  ui.sample.textContent = service.sampleType || "Not specified";
  ui.minimum.textContent = service.minimumSampleQuantity != null && service.sampleUnit
    ? `${service.minimumSampleQuantity} ${service.sampleUnit}`
    : "Not specified";
  ui.equipmentModelSpec.textContent = equipment.model || "Not specified";
  ui.providerName.textContent = provider.name || "Provider Laboratory";
  ui.providerAddress.textContent = [provider.streetAddress, provider.city, provider.state, provider.postalCode]
    .filter(Boolean).join(", ") || "Location not provided";
  ui.providerVerification.textContent = providerIsVerified
    ? "Verified Provider"
    : "Verification unavailable";
  ui.providerVerification.classList.toggle(
    "provider-verification--unverified",
    !providerIsVerified
  );
  ui.providerStars.textContent = "★".repeat(filledStars) + "☆".repeat(5 - filledStars);
  ui.providerRating.textContent = `${ratingValue} / 5`;
  ui.providerReviews.textContent = `(${reviews.length} review${reviews.length === 1 ? "" : "s"})`;
  ui.slotCount.textContent = `${availableSlots.length} available`;
  ui.category.textContent = "Test Service";
  ui.image.alt = equipment.name ? `${equipment.name} equipment` : "Provider equipment";
  ui.visualName.textContent = equipment.name || "Equipment";
  try {
    const imageRecord = await getEquipmentImage(equipment.id);
    const source = imageUrl(imageRecord);
    if (source) {
      ui.image.src = source;
      ui.image.classList.remove("hidden");
      ui.imagePlaceholder.classList.add("hidden");
    }
  } catch (error) {
    console.error("Unable to load the provider equipment image.", error);
    ui.visualName.textContent = "Equipment image could not be loaded";
  }
  ui.chooseSlot.disabled = !isAvailable;
  ui.chooseSlot.addEventListener("click", () => {
    const params = new URLSearchParams({
      id: service.id,
      equipmentId: equipment.id
    });
    location.href = `available-slots.html?${params.toString()}`;
  });

  ui.loading.classList.add("hidden");
  ui.notFound.classList.add("hidden");
  ui.content.classList.remove("hidden");
}

if (session) {
  updateSidebarBrand();
  window.addEventListener("resize", updateSidebarBrand);
  renderDetails();
}
