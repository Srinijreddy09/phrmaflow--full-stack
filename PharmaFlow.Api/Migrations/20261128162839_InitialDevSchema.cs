using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmaFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialDevSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dev");

            migrationBuilder.CreateTable(
                name: "laboratories",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "ACTIVE"),
                    description = table.Column<string>(type: "text", nullable: true),
                    street_address = table.Column<string>(type: "text", nullable: false),
                    city = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    country = table.Column<string>(type: "text", nullable: false, defaultValue: "India"),
                    postal_code = table.Column<string>(type: "text", nullable: false),
                    phone_country_code = table.Column<string>(type: "text", nullable: false, defaultValue: "+91"),
                    phone_number = table.Column<string>(type: "text", nullable: false),
                    licence_number = table.Column<string>(type: "text", nullable: false),
                    issuing_authority = table.Column<string>(type: "text", nullable: false),
                    licence_issued_on = table.Column<DateOnly>(type: "date", nullable: true),
                    licence_expires_on = table.Column<DateOnly>(type: "date", nullable: true),
                    working_days = table.Column<string[]>(type: "text[]", nullable: true),
                    opening_time = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    closing_time = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_laboratories", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "equipment",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    laboratory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    model = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "ACTIVE"),
                    is_draft = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    image_storage_key = table.Column<string>(type: "text", nullable: true),
                    published_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_equipment", x => x.id);
                    table.ForeignKey(
                        name: "FK_equipment_laboratories_laboratory_id",
                        column: x => x.laboratory_id,
                        principalSchema: "dev",
                        principalTable: "laboratories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "users",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    laboratory_id = table.Column<Guid>(type: "uuid", nullable: true),
                    full_name = table.Column<string>(type: "text", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "PENDING"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                    table.ForeignKey(
                        name: "FK_users_laboratories_laboratory_id",
                        column: x => x.laboratory_id,
                        principalSchema: "dev",
                        principalTable: "laboratories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "services",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    equipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    price = table.Column<decimal>(type: "numeric", nullable: false),
                    currency = table.Column<string>(type: "text", nullable: false, defaultValue: "INR"),
                    minimum_sample_quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    sample_unit = table.Column<string>(type: "text", nullable: false),
                    sample_type = table.Column<string>(type: "text", nullable: false),
                    estimated_duration = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "ACTIVE"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_services", x => x.id);
                    table.ForeignKey(
                        name: "FK_services_equipment_equipment_id",
                        column: x => x.equipment_id,
                        principalSchema: "dev",
                        principalTable: "equipment",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "password_reset_tokens",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "text", nullable: false),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_password_reset_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_password_reset_tokens_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "dev",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "registrations",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    laboratory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    submitted_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "PENDING"),
                    admin_remark = table.Column<string>(type: "text", nullable: true),
                    submission_attempt = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1),
                    submitted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    decided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registrations", x => x.id);
                    table.ForeignKey(
                        name: "FK_registrations_laboratories_laboratory_id",
                        column: x => x.laboratory_id,
                        principalSchema: "dev",
                        principalTable: "laboratories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_registrations_users_decided_by_user_id",
                        column: x => x.decided_by_user_id,
                        principalSchema: "dev",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_registrations_users_submitted_by_user_id",
                        column: x => x.submitted_by_user_id,
                        principalSchema: "dev",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "availability_slots",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    available_on = table.Column<DateOnly>(type: "date", nullable: false),
                    starts_at = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    ends_at = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "AVAILABLE"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_availability_slots", x => x.id);
                    table.ForeignKey(
                        name: "FK_availability_slots_services_service_id",
                        column: x => x.service_id,
                        principalSchema: "dev",
                        principalTable: "services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "registration_documents",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    registration_id = table.Column<Guid>(type: "uuid", nullable: false),
                    uploaded_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    storage_key = table.Column<string>(type: "text", nullable: false),
                    original_filename = table.Column<string>(type: "text", nullable: false),
                    content_type = table.Column<string>(type: "text", nullable: false),
                    file_size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    uploaded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registration_documents", x => x.id);
                    table.ForeignKey(
                        name: "FK_registration_documents_registrations_registration_id",
                        column: x => x.registration_id,
                        principalSchema: "dev",
                        principalTable: "registrations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_registration_documents_users_uploaded_by_user_id",
                        column: x => x.uploaded_by_user_id,
                        principalSchema: "dev",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "registration_status_history",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    registration_id = table.Column<Guid>(type: "uuid", nullable: false),
                    changed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    remark = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registration_status_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_registration_status_history_registrations_registration_id",
                        column: x => x.registration_id,
                        principalSchema: "dev",
                        principalTable: "registrations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_registration_status_history_users_changed_by_user_id",
                        column: x => x.changed_by_user_id,
                        principalSchema: "dev",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bookings",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    requester_laboratory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    availability_slot_id = table.Column<Guid>(type: "uuid", nullable: false),
                    agreed_price = table.Column<decimal>(type: "numeric", nullable: false),
                    currency = table.Column<string>(type: "text", nullable: false, defaultValue: "INR"),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "PENDING_PROVIDER_APPROVAL"),
                    decision_reason = table.Column<string>(type: "text", nullable: true),
                    requested_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    cancelled_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bookings", x => x.id);
                    table.ForeignKey(
                        name: "FK_bookings_availability_slots_availability_slot_id",
                        column: x => x.availability_slot_id,
                        principalSchema: "dev",
                        principalTable: "availability_slots",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bookings_laboratories_requester_laboratory_id",
                        column: x => x.requester_laboratory_id,
                        principalSchema: "dev",
                        principalTable: "laboratories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bookings_services_service_id",
                        column: x => x.service_id,
                        principalSchema: "dev",
                        principalTable: "services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "booking_samples",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sample_name = table.Column<string>(type: "text", nullable: false),
                    sample_type = table.Column<string>(type: "text", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    unit = table.Column<string>(type: "text", nullable: false),
                    handling_instructions = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_booking_samples", x => x.id);
                    table.ForeignKey(
                        name: "FK_booking_samples_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dev",
                        principalTable: "bookings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "booking_status_history",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    changed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_booking_status_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_booking_status_history_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dev",
                        principalTable: "bookings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_booking_status_history_users_changed_by_user_id",
                        column: x => x.changed_by_user_id,
                        principalSchema: "dev",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ratings",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    score = table.Column<short>(type: "smallint", nullable: false),
                    comment = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ratings", x => x.id);
                    table.ForeignKey(
                        name: "FK_ratings_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dev",
                        principalTable: "bookings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reports",
                schema: "dev",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    uploaded_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    storage_key = table.Column<string>(type: "text", nullable: false),
                    original_filename = table.Column<string>(type: "text", nullable: false),
                    content_type = table.Column<string>(type: "text", nullable: false),
                    file_size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    uploaded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reports", x => x.id);
                    table.ForeignKey(
                        name: "FK_reports_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dev",
                        principalTable: "bookings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reports_users_uploaded_by_user_id",
                        column: x => x.uploaded_by_user_id,
                        principalSchema: "dev",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_availability_slots_service_id",
                schema: "dev",
                table: "availability_slots",
                column: "service_id");

            migrationBuilder.CreateIndex(
                name: "IX_booking_samples_booking_id",
                schema: "dev",
                table: "booking_samples",
                column: "booking_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_booking_status_history_booking_id",
                schema: "dev",
                table: "booking_status_history",
                column: "booking_id");

            migrationBuilder.CreateIndex(
                name: "IX_booking_status_history_changed_by_user_id",
                schema: "dev",
                table: "booking_status_history",
                column: "changed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_bookings_availability_slot_id",
                schema: "dev",
                table: "bookings",
                column: "availability_slot_id");

            migrationBuilder.CreateIndex(
                name: "IX_bookings_requester_laboratory_id",
                schema: "dev",
                table: "bookings",
                column: "requester_laboratory_id");

            migrationBuilder.CreateIndex(
                name: "IX_bookings_service_id",
                schema: "dev",
                table: "bookings",
                column: "service_id");

            migrationBuilder.CreateIndex(
                name: "IX_equipment_laboratory_id",
                schema: "dev",
                table: "equipment",
                column: "laboratory_id");

            migrationBuilder.CreateIndex(
                name: "IX_password_reset_tokens_user_id",
                schema: "dev",
                table: "password_reset_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_ratings_booking_id",
                schema: "dev",
                table: "ratings",
                column: "booking_id");

            migrationBuilder.CreateIndex(
                name: "IX_registration_documents_registration_id",
                schema: "dev",
                table: "registration_documents",
                column: "registration_id");

            migrationBuilder.CreateIndex(
                name: "IX_registration_documents_uploaded_by_user_id",
                schema: "dev",
                table: "registration_documents",
                column: "uploaded_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_registration_status_history_changed_by_user_id",
                schema: "dev",
                table: "registration_status_history",
                column: "changed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_registration_status_history_registration_id",
                schema: "dev",
                table: "registration_status_history",
                column: "registration_id");

            migrationBuilder.CreateIndex(
                name: "IX_registrations_decided_by_user_id",
                schema: "dev",
                table: "registrations",
                column: "decided_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_registrations_laboratory_id",
                schema: "dev",
                table: "registrations",
                column: "laboratory_id");

            migrationBuilder.CreateIndex(
                name: "IX_registrations_submitted_by_user_id",
                schema: "dev",
                table: "registrations",
                column: "submitted_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_reports_booking_id",
                schema: "dev",
                table: "reports",
                column: "booking_id");

            migrationBuilder.CreateIndex(
                name: "IX_reports_uploaded_by_user_id",
                schema: "dev",
                table: "reports",
                column: "uploaded_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_services_equipment_id",
                schema: "dev",
                table: "services",
                column: "equipment_id");

            migrationBuilder.CreateIndex(
                name: "IX_users_laboratory_id",
                schema: "dev",
                table: "users",
                column: "laboratory_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "booking_samples",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "booking_status_history",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "password_reset_tokens",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "ratings",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "registration_documents",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "registration_status_history",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "reports",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "registrations",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "bookings",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "users",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "availability_slots",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "services",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "equipment",
                schema: "dev");

            migrationBuilder.DropTable(
                name: "laboratories",
                schema: "dev");
        }
    }
}
