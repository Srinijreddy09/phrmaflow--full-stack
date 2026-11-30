const icon = document.getElementById("statusIcon");
const title = document.getElementById("statusTitle");
const message = document.getElementById("statusMessage");
icon.textContent = "!";
icon.classList.add("is-deactivated");
title.textContent = "Account Deactivated";
message.textContent = "This account is currently inactive. Contact the administrator for help.";
