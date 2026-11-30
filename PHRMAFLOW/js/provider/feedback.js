import { initProvider, toast } from "./provider-common.js";
import { apiGet } from "../shared/api-client.js";
import { openOverlay, bindOverlayClosers } from "../shared/modal.js";

const session = initProvider();
bindOverlayClosers();
const $ = id => document.getElementById(id);
const search = $("search");
const serviceFilter = $("serviceFilter");
const ratingFilter = $("ratingFilter");
const rows = $("rows");
const feedbackCount = $("feedbackCount");
const averageRating = $("averageRating");
const averageStars = $("averageStars");
const reviewCount = $("reviewCount");
const ratingDistribution = $("ratingDistribution");
const feedbackTitle = $("feedbackTitle");
const feedbackDetail = $("feedbackDetail");
const applyFiltersButton = $("applyFilters");
const clearFilters = $("clearFilters");
const applied = { query: "", service: "ALL", rating: "ALL" };
let ratings = [];
let services = [];
const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, c => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
}[c]));
const formatDate = value => new Date(value).toLocaleDateString("en-IN");
const tone = rating => rating >= 4 ? "success" : rating === 3 ? "warning" : "danger";
const starMarkup = value => `<span class="star-row" aria-label="${value} out of 5 stars"><span class="star-on">${"★".repeat(value)}</span><span class="star-off">${"☆".repeat(5 - value)}</span></span>`;

function renderSummary() {
  const average = ratings.length ? ratings.reduce((sum, rating) => sum + rating.score, 0) / ratings.length : 0;
  averageRating.textContent = average ? average.toFixed(1) : "No ratings yet";
  averageStars.innerHTML = average ? starMarkup(Math.round(average)) : "";
  reviewCount.textContent = ratings.length
    ? `Based on ${ratings.length} completed service review${ratings.length === 1 ? "" : "s"}`
    : "";
  const counts = { 1: 0, 2: 0, 3: 0, 4: 0, 5: 0 };
  ratings.forEach(rating => { counts[rating.score] += 1; });
  ratingDistribution.innerHTML = [5, 4, 3, 2, 1].map(score => {
    const count = counts[score];
    const percent = ratings.length ? count / ratings.length * 100 : 0;
    return `<div class="distribution-row"><span>${score} <i class="star-on" aria-hidden="true">★</i></span><div class="distribution-bar"><div class="distribution-fill tone-${tone(score)}" style="width:${percent}%"></div></div><strong>${count}</strong></div>`;
  }).join("");
}

function render() {
  const query = applied.query;
  const data = ratings.filter(rating =>
    (applied.service === "ALL" || rating.serviceId === applied.service) &&
    (applied.rating === "ALL" || String(rating.score) === applied.rating) &&
    (!query || rating.bookingId.toLowerCase().includes(query) || rating.requesterLaboratoryName.toLowerCase().includes(query))
  );
  feedbackCount.textContent = `${data.length} review${data.length === 1 ? "" : "s"}`;
  rows.innerHTML = data.length ? data.map(rating => `<tr>
    <td><strong>${escapeHtml(rating.bookingId)}</strong><br><small>${formatDate(rating.createdAt)}</small></td>
    <td>${escapeHtml(rating.requesterLaboratoryName)}</td><td>${escapeHtml(rating.serviceName)}</td>
    <td><span class="rating-cell">${starMarkup(rating.score)}<span class="rating-pill ${tone(rating.score)}">${rating.score}/5</span></span></td>
    <td><span class="feedback-comment${rating.comment ? "" : " is-empty"}">${rating.comment ? escapeHtml(rating.comment) : "No comment"}</span></td>
    <td><button class="btn btn-small" data-id="${escapeHtml(rating.id)}">View Details</button></td></tr>`).join("")
    : '<tr><td colspan="6"><div class="empty">No completed-service feedback matches the filters.</div></td></tr>';
  rows.querySelectorAll("[data-id]").forEach(button => button.onclick = () => show(button.dataset.id));
}

function show(id) {
  const rating = ratings.find(item => item.id === id);
  if (!rating) return;
  feedbackTitle.textContent = `Feedback for ${rating.bookingId}`;
  feedbackDetail.innerHTML = `<div class="testing-summary"><div class="detail-grid">
    <div class="detail-item"><strong>Booking ID</strong>${escapeHtml(rating.bookingId)}</div>
    <div class="detail-item"><strong>Requester Laboratory</strong>${escapeHtml(rating.requesterLaboratoryName)}</div>
    <div class="detail-item"><strong>Testing Service</strong>${escapeHtml(rating.serviceName)}</div>
    <div class="detail-item"><strong>Submitted Date</strong>${formatDate(rating.createdAt)}</div></div></div>
    <div class="feedback-rating-card ${tone(rating.score)}"><span>Rating Received</span><div class="feedback-stars">${starMarkup(rating.score)}</div><small>${rating.score}/5</small></div>
    <div class="sample-card"><h3>Requester Feedback</h3><p class="feedback-text">${rating.comment ? escapeHtml(rating.comment) : "No written feedback was submitted."}</p></div>
    <div class="status-note">Ratings and feedback are read-only and cannot be changed by the Service Provider.</div>`;
  openOverlay("feedbackOverlay");
}

function applyFilters() {
  applied.query = search.value.trim().toLowerCase();
  applied.service = serviceFilter.value;
  applied.rating = ratingFilter.value;
  render();
}

applyFiltersButton.onclick = applyFilters;
search.addEventListener("keydown", event => { if (event.key === "Enter") applyFilters(); });
clearFilters.onclick = () => {
  search.value = "";
  serviceFilter.value = "ALL";
  ratingFilter.value = "ALL";
  applyFilters();
  toast.info("Filters cleared.");
};

Promise.all([apiGet("/ratings"), apiGet("/services/mine")]).then(([allRatings, ownServices]) => {
  ratings = allRatings.filter(rating => rating.providerLaboratoryId === session.labId);
  services = ownServices;
  serviceFilter.innerHTML = '<option value="ALL">All Services</option>' +
    services.map(service => `<option value="${escapeHtml(service.id)}">${escapeHtml(service.name)}</option>`).join("");
  renderSummary();
  render();
}).catch(error => {
  console.error("Unable to load provider feedback.", error);
  toast.error(error.message || "Unable to load feedback.");
});
