import { initRequester, todayAsLocalDate } from "./requester-common.js";
import { apiGet, apiPost } from "../shared/api-client.js";
import { showCustomAlert, showCustomToast } from "../shared/dialogs.js";

const session = initRequester();
const MIN_PAGE_SIZE = 5;
const MOBILE_PAGE_SIZE = 6;
const byId = id => document.getElementById(id);
const ui = {
  loading: byId("loadingState"),
  notFound: byId("notFoundState"),
  content: byId("slotsContent"),
  close: byId("closeSlots"),
  back: byId("backToDetails"),
  slotCount: byId("slotCount"),
  slotList: byId("slotList"),
  tableWrap: document.querySelector(".slot-table-wrap"),
  pageSummary: byId("slotPageSummary"),
  selectedSlotSummary: byId("selectedSlotSummary"),
  pagination: byId("slotPagination"),
  requestBooking: byId("requestBooking")
};

const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, character => ({
  "&": "&amp;",
  "<": "&lt;",
  ">": "&gt;",
  '"': "&quot;",
  "'": "&#39;"
}[character]));

let selectedSlotId = null;
let serviceContext = null;
let availableSlots = [];
let currentPage = 1;
let pageSize = MIN_PAGE_SIZE;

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

function slotForUi(slot) {
  return {
    ...slot,
    date: slot.availableOn,
    start: String(slot.startsAt).slice(0, 5),
    end: String(slot.endsAt).slice(0, 5)
  };
}

function dateLabel(value) {
  const [year, month, day] = value.split("-").map(Number);
  return new Date(year, month - 1, day).toLocaleDateString("en-IN", {
    weekday: "short",
    day: "numeric",
    month: "short",
    year: "numeric"
  });
}

function setNotFound() {
  ui.loading.classList.add("hidden");
  ui.content.classList.add("hidden");
  ui.notFound.classList.remove("hidden");
}

function renderPagination(totalPages) {
  const firstRangePage = currentPage <= 2 ? 1 : currentPage - 1;
  const lastRangePage = currentPage <= 2 ? Math.min(totalPages, 3) : Math.min(totalPages, currentPage + 1);
  const pageNumbers = new Set([1, totalPages]);
  for (let page = firstRangePage; page <= lastRangePage; page++) pageNumbers.add(page);
  const pages = [...pageNumbers].sort((a, b) => a - b);
  const pageItems = [];
  pages.forEach((page, index) => {
    if (index > 0 && page - pages[index - 1] > 1) {
      pageItems.push('<span class="slot-page-ellipsis" aria-hidden="true">…</span>');
    }
    pageItems.push(`
      <button class="slot-page-button" type="button" data-page="${page}"
        aria-label="Page ${page}" ${page === currentPage ? 'aria-current="page"' : ""}>
        ${page}
      </button>
    `);
  });

  ui.pagination.innerHTML = `
    <button class="slot-page-button slot-page-arrow" type="button" data-page="${currentPage - 1}"
      aria-label="Previous page" ${currentPage === 1 ? "disabled" : ""}>
      <svg viewBox="0 0 16 16" aria-hidden="true"><path d="m10 3-5 5 5 5" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"></path></svg>
    </button>
    ${pageItems.join("")}
    <button class="slot-page-button slot-page-arrow" type="button" data-page="${currentPage + 1}"
      aria-label="Next page" ${currentPage === totalPages ? "disabled" : ""}>
      <svg viewBox="0 0 16 16" aria-hidden="true"><path d="m6 3 5 5-5 5" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"></path></svg>
    </button>
  `;
}

function updatePageSize() {
  if (!window.matchMedia("(min-width: 901px)").matches) {
    pageSize = MOBILE_PAGE_SIZE;
  } else {
    const availableHeight = ui.tableWrap.clientHeight - 50;
    pageSize = Math.max(MIN_PAGE_SIZE, Math.floor(availableHeight / 50));
  }
  currentPage = Math.min(
    currentPage,
    Math.max(1, Math.ceil(availableSlots.length / pageSize))
  );
}

function renderCurrentPage() {
  updatePageSize();
  const totalPages = Math.max(1, Math.ceil(availableSlots.length / pageSize));
  const startIndex = (currentPage - 1) * pageSize;
  const visibleSlots = availableSlots.slice(startIndex, startIndex + pageSize);
  const firstSlotNumber = availableSlots.length ? startIndex + 1 : 0;
  const lastSlotNumber = Math.min(startIndex + pageSize, availableSlots.length);

  ui.pageSummary.textContent = availableSlots.length
    ? `Showing ${firstSlotNumber}–${lastSlotNumber} of ${availableSlots.length} slots`
    : "No available slots to show";
  ui.slotList.innerHTML = visibleSlots.length
    ? visibleSlots.map(slot => {
      const selected = slot.id === selectedSlotId;
      return `
        <tr class="slot-choice">
          <td>
            <label class="slot-radio-label">
              <input type="radio" name="selectedSlot" value="${escapeHtml(slot.id)}"
                aria-label="Select ${escapeHtml(dateLabel(slot.date))}, ${escapeHtml(slot.start)} to ${escapeHtml(slot.end)}"
                ${selected ? "checked" : ""}>
            </label>
          </td>
          <td><strong class="slot-choice-date">${escapeHtml(dateLabel(slot.date))}</strong></td>
          <td><span class="slot-choice-time">${escapeHtml(slot.start)}</span></td>
          <td><span class="slot-choice-time">${escapeHtml(slot.end)}</span></td>
          <td><span class="slot-choice-status">Available</span></td>
        </tr>
      `;
    }).join("")
    : '<tr class="slot-empty-row"><td colspan="5"><div class="slot-empty">No future slots are currently available for this service.</div></td></tr>';
  ui.slotList.querySelectorAll(".slot-choice").forEach(row => {
    row.classList.toggle("selected", row.querySelector('input[name="selectedSlot"]')?.value === selectedSlotId);
  });
  ui.tableWrap.classList.toggle("has-results", visibleSlots.length > 0);
  ui.requestBooking.disabled = !selectedSlotId;
  renderPagination(totalPages);
}

function renderSlotList(slots) {
  availableSlots = slots;
  currentPage = 1;
  selectedSlotId = null;
  ui.slotCount.textContent = `${slots.length} slot${slots.length === 1 ? "" : "s"}`;
  ui.selectedSlotSummary.textContent = "";
  ui.selectedSlotSummary.classList.add("hidden");
  renderCurrentPage();
}

async function renderPage() {
  const query = new URLSearchParams(location.search);
  const serviceId = query.get("id");
  if (!serviceId) {
    setNotFound();
    return;
  }

  try {
    const equipmentId = query.get("equipmentId");
    const [service, equipment] = await Promise.all([
      apiGet(`/services/${encodeURIComponent(serviceId)}`),
      equipmentId
        ? apiGet(`/equipment/${encodeURIComponent(equipmentId)}`)
        : Promise.resolve(null)
    ]);
    if (!service || !equipment || equipment.isDraft) {
      setNotFound();
      return;
    }
    const [provider, slots] = await Promise.all([
      apiGet(`/laboratories/${encodeURIComponent(equipment.laboratoryId)}`),
      apiGet(`/availability?serviceId=${encodeURIComponent(service.id)}`)
    ]);
    if (!provider) {
      setNotFound();
      return;
    }
    serviceContext = { equipment, service, provider };
    const availableSlots = slots
      .filter(slot => slot.status === "AVAILABLE" && slot.availableOn >= todayAsLocalDate())
      .map(slotForUi)
      .sort((a, b) => `${a.date} ${a.start}`.localeCompare(`${b.date} ${b.start}`));
    const detailUrl = `service-details.html?id=${encodeURIComponent(service.id)}&equipmentId=${encodeURIComponent(equipment.id)}`;
    ui.close.href = detailUrl;
    ui.back.href = detailUrl;
    ui.loading.classList.add("hidden");
    ui.notFound.classList.add("hidden");
    ui.content.classList.remove("hidden");
    renderSlotList(availableSlots);
  } catch (error) {
    if (error.status === 404) {
      setNotFound();
      return;
    }
    throw error;
  }
}

ui.slotList.addEventListener("change", event => {
  const input = event.target.closest('input[name="selectedSlot"]');
  if (!input) return;
  selectedSlotId = input.value;
  ui.requestBooking.disabled = false;
  const selectedSlot = availableSlots.find(slot => slot.id === selectedSlotId);
  ui.selectedSlotSummary.textContent = selectedSlot
    ? `Selected: ${dateLabel(selectedSlot.date)} · ${selectedSlot.start}–${selectedSlot.end}`
    : "";
  ui.selectedSlotSummary.classList.toggle("hidden", !selectedSlot);
  ui.slotList.querySelectorAll(".slot-choice").forEach(choice => {
    choice.classList.toggle("selected", choice.contains(input));
  });
});

ui.pagination.addEventListener("click", event => {
  const button = event.target.closest("button[data-page]");
  if (!button || button.disabled) return;
  const page = Number(button.dataset.page);
  const totalPages = Math.max(1, Math.ceil(availableSlots.length / pageSize));
  if (!Number.isInteger(page) || page < 1 || page > totalPages || page === currentPage) return;
  currentPage = page;
  renderCurrentPage();
  ui.tableWrap.scrollIntoView({
    behavior: window.matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth",
    block: "start"
  });
});

ui.requestBooking.addEventListener("click", async () => {
  if (!selectedSlotId || !serviceContext) {
    await showCustomAlert({
      title: "Select a Slot",
      message: "Select an available slot before requesting a booking.",
      type: "warning"
    });
    return;
  }

  const slots = await apiGet(`/availability?serviceId=${encodeURIComponent(serviceContext.service.id)}`);
  const slot = slots.find(item =>
    item.id === selectedSlotId &&
    item.status === "AVAILABLE" &&
    item.availableOn >= todayAsLocalDate()
  );
  if (!slot) {
    await showCustomAlert({
      title: "Slot No Longer Available",
      message: "This slot is no longer available. Choose another available slot.",
      type: "warning"
    });
    window.location.reload();
    return;
  }
  const booking = await apiPost("/bookings", {
    serviceId: serviceContext.service.id,
    availabilitySlotId: selectedSlotId
  });
  sessionStorage.setItem("pharmaflow-payment-toast", "Booking created. Complete payment to send it for provider approval.");
  await showCustomToast({
    title: "Booking Created",
    message: "Continue to payment to send your booking for provider approval.",
    type: "success",
    duration: 1400
  });
  location.href = `payment.html?bookingId=${encodeURIComponent(booking.id)}`;
});

if (session) {
  updateSidebarBrand();
  window.addEventListener("resize", updateSidebarBrand);
  window.addEventListener("resize", renderCurrentPage);
  renderPage();
}
