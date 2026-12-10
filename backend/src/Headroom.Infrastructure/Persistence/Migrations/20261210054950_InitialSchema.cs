using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Headroom.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "budget_styles",
                columns: table => new
                {
                    id = table.Column<short>(type: "smallint", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    needs_pct = table.Column<short>(type: "smallint", nullable: false),
                    wants_pct = table.Column<short>(type: "smallint", nullable: false),
                    savings_pct = table.Column<short>(type: "smallint", nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    sort_order = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_budget_styles", x => x.id);
                    table.CheckConstraint("ck_budget_styles_pct_range", "needs_pct BETWEEN 0 AND 100 AND wants_pct BETWEEN 0 AND 100 AND savings_pct BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_budget_styles_pct_sum", "needs_pct + wants_pct + savings_pct = 100");
                });

            migrationBuilder.CreateTable(
                name: "category_templates",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    parent_code = table.Column<string>(type: "text", nullable: true),
                    name = table.Column<string>(type: "text", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: true),
                    bucket = table.Column<string>(type: "text", nullable: true),
                    sort_order = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_category_templates", x => x.code);
                    table.CheckConstraint("ck_category_templates_bucket", "bucket IN ('need', 'want', 'savings')");
                    table.CheckConstraint("ck_category_templates_kind", "kind IN ('income', 'fixed', 'flexible', 'sinking', 'transfer')");
                    table.CheckConstraint("ck_category_templates_shape", "(parent_code IS NULL AND kind IS NULL AND bucket IS NULL) OR (parent_code IS NOT NULL AND kind IN ('income','transfer') AND bucket IS NULL) OR (parent_code IS NOT NULL AND kind IN ('fixed','flexible','sinking') AND bucket IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_category_templates_category_templates_parent_code",
                        column: x => x.parent_code,
                        principalTable: "category_templates",
                        principalColumn: "code");
                });

            migrationBuilder.CreateTable(
                name: "data_protection_keys",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    friendly_name = table.Column<string>(type: "text", nullable: true),
                    xml = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_data_protection_keys", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "job_runs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    job_name = table.Column<string>(type: "text", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    finished_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    detail = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_runs", x => x.id);
                    table.CheckConstraint("ck_job_runs_status", "status IN ('running', 'succeeded', 'failed')");
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    display_name = table.Column<string>(type: "text", nullable: false),
                    time_zone = table.Column<string>(type: "text", nullable: false, defaultValueSql: "'America/New_York'"),
                    is_demo = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    real_linking_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    lockout_count = table.Column<short>(type: "smallint", nullable: false, defaultValueSql: "0"),
                    last_lockout_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    security_stamp = table.Column<string>(type: "text", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_display_name", "char_length(display_name) <= 80");
                });

            migrationBuilder.CreateTable(
                name: "webhook_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    provider = table.Column<string>(type: "text", nullable: false),
                    dedupe_key = table.Column<string>(type: "text", nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_webhook_events", x => x.id);
                    table.CheckConstraint("ck_webhook_events_status", "status IN ('received', 'processed', 'failed')");
                });

            migrationBuilder.CreateTable(
                name: "provider_category_map",
                columns: table => new
                {
                    provider = table.Column<string>(type: "text", nullable: false),
                    provider_category = table.Column<string>(type: "text", nullable: false),
                    template_code = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_provider_category_map", x => new { x.provider, x.provider_category });
                    table.ForeignKey(
                        name: "fk_provider_category_map_category_templates_template_code",
                        column: x => x.template_code,
                        principalTable: "category_templates",
                        principalColumn: "code");
                });

            migrationBuilder.CreateTable(
                name: "role_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_role_claims_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "audit_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    event_type = table.Column<string>(type: "text", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: true),
                    failure_reason = table.Column<string>(type: "text", nullable: true),
                    attempted_email = table.Column<string>(type: "text", nullable: true),
                    ip_address = table.Column<IPAddress>(type: "inet", nullable: true),
                    user_agent = table.Column<string>(type: "text", nullable: true),
                    detail = table.Column<string>(type: "jsonb", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_events", x => x.id);
                    table.CheckConstraint("ck_audit_events_attempted_email", "char_length(attempted_email) <= 256");
                    table.CheckConstraint("ck_audit_events_event_type", "event_type IN ('login_attempt', 'logout', 'lockout_started', 'lockout_cleared', 'password_changed', 'password_reset_requested', 'mfa_enabled', 'mfa_disabled', 'mfa_challenge', 'recovery_code_used', 'connection_linked', 'connection_removed', 'real_linking_toggled', 'data_exported', 'account_deleted')");
                    table.CheckConstraint("ck_audit_events_failure_reason", "failure_reason IN ('bad_password', 'unknown_user', 'locked_out', 'mfa_failed', 'email_unconfirmed', 'rate_limited')");
                    table.CheckConstraint("ck_audit_events_outcome", "outcome IN ('success', 'failure')");
                    table.CheckConstraint("ck_audit_events_user_agent", "char_length(user_agent) <= 256");
                    table.ForeignKey(
                        name: "fk_audit_events_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "budget_months",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    month = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValueSql: "'open'"),
                    expected_income_override = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_budget_months", x => x.id);
                    table.CheckConstraint("ck_budget_months_first_day", "EXTRACT(DAY FROM month) = 1");
                    table.CheckConstraint("ck_budget_months_status", "status IN ('open', 'closed')");
                    table.ForeignKey(
                        name: "fk_budget_months_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "budget_profiles",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    budget_style_id = table.Column<short>(type: "smallint", nullable: true),
                    needs_pct = table.Column<short>(type: "smallint", nullable: false),
                    wants_pct = table.Column<short>(type: "smallint", nullable: false),
                    savings_pct = table.Column<short>(type: "smallint", nullable: false),
                    income_mode = table.Column<string>(type: "text", nullable: false, defaultValueSql: "'recurring'"),
                    manual_monthly_income = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    safety_buffer = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false, defaultValueSql: "0"),
                    income_lookahead_days = table.Column<short>(type: "smallint", nullable: false, defaultValueSql: "0"),
                    wizard_completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_budget_profiles", x => x.user_id);
                    table.CheckConstraint("ck_budget_profiles_income_mode", "income_mode IN ('recurring', 'median_3m', 'min_3m', 'manual')");
                    table.CheckConstraint("ck_budget_profiles_lookahead", "income_lookahead_days BETWEEN 0 AND 7");
                    table.CheckConstraint("ck_budget_profiles_manual_income", "manual_monthly_income >= 0");
                    table.CheckConstraint("ck_budget_profiles_manual_income_required", "income_mode <> 'manual' OR manual_monthly_income IS NOT NULL");
                    table.CheckConstraint("ck_budget_profiles_pct_range", "needs_pct BETWEEN 0 AND 100 AND wants_pct BETWEEN 0 AND 100 AND savings_pct BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_budget_profiles_pct_sum", "needs_pct + wants_pct + savings_pct = 100");
                    table.CheckConstraint("ck_budget_profiles_safety_buffer", "safety_buffer >= 0");
                    table.ForeignKey(
                        name: "fk_budget_profiles_budget_styles_budget_style_id",
                        column: x => x.budget_style_id,
                        principalTable: "budget_styles",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_budget_profiles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "categories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    template_code = table.Column<string>(type: "text", nullable: true),
                    name = table.Column<string>(type: "text", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: true),
                    bucket = table.Column<string>(type: "text", nullable: true),
                    is_archived = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    sort_order = table.Column<short>(type: "smallint", nullable: false, defaultValueSql: "0"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categories", x => x.id);
                    table.CheckConstraint("ck_categories_bucket", "bucket IN ('need', 'want', 'savings')");
                    table.CheckConstraint("ck_categories_kind", "kind IN ('income', 'fixed', 'flexible', 'sinking', 'transfer')");
                    table.CheckConstraint("ck_categories_name", "char_length(name) <= 60");
                    table.CheckConstraint("ck_categories_shape", "(parent_id IS NULL AND kind IS NULL AND bucket IS NULL) OR (parent_id IS NOT NULL AND kind IN ('income','transfer') AND bucket IS NULL) OR (parent_id IS NOT NULL AND kind IN ('fixed','flexible','sinking') AND bucket IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_categories_categories_parent_id",
                        column: x => x.parent_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_categories_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "connections",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider = table.Column<string>(type: "text", nullable: false),
                    environment = table.Column<string>(type: "text", nullable: false),
                    external_item_id = table.Column<string>(type: "text", nullable: true),
                    institution_id = table.Column<string>(type: "text", nullable: true),
                    institution_name = table.Column<string>(type: "text", nullable: false),
                    encrypted_credential = table.Column<byte[]>(type: "bytea", nullable: false),
                    wrapped_data_key = table.Column<byte[]>(type: "bytea", nullable: false),
                    key_version = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValueSql: "'active'"),
                    status_detail = table.Column<string>(type: "text", nullable: true),
                    sync_cursor = table.Column<string>(type: "text", nullable: true),
                    last_synced_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    consent_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_connections", x => x.id);
                    table.CheckConstraint("ck_connections_environment", "environment IN ('sandbox', 'production')");
                    table.CheckConstraint("ck_connections_provider", "provider IN ('plaid', 'simplefin', 'schwab')");
                    table.CheckConstraint("ck_connections_status", "status IN ('active', 'reauth_required', 'error', 'disconnected')");
                    table.ForeignKey(
                        name: "fk_connections_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "idempotency_keys",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    key = table.Column<Guid>(type: "uuid", nullable: false),
                    request_hash = table.Column<string>(type: "text", nullable: false),
                    status_code = table.Column<short>(type: "smallint", nullable: true),
                    response_body = table.Column<string>(type: "jsonb", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_idempotency_keys", x => new { x.user_id, x.key });
                    table.ForeignKey(
                        name: "fk_idempotency_keys_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_claims_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_logins",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    provider_key = table.Column<string>(type: "text", nullable: false),
                    provider_display_name = table.Column<string>(type: "text", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_logins", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "fk_user_logins_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_roles", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_user_roles_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_tokens",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_tokens", x => new { x.user_id, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "fk_user_tokens_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "category_budgets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    budget_month_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category_id = table.Column<Guid>(type: "uuid", nullable: false),
                    planned_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    rollover_mode = table.Column<string>(type: "text", nullable: false, defaultValueSql: "'none'"),
                    carry_in = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false, defaultValueSql: "0"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_category_budgets", x => x.id);
                    table.CheckConstraint("ck_category_budgets_planned_amount", "planned_amount >= 0");
                    table.CheckConstraint("ck_category_budgets_rollover_mode", "rollover_mode IN ('none', 'surplus', 'surplus_and_deficit')");
                    table.ForeignKey(
                        name: "fk_category_budgets_budget_months_budget_month_id",
                        column: x => x.budget_month_id,
                        principalTable: "budget_months",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_category_budgets_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_category_budgets_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sinking_funds",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    recurrence = table.Column<string>(type: "text", nullable: false, defaultValueSql: "'none'"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sinking_funds", x => x.id);
                    table.CheckConstraint("ck_sinking_funds_recurrence", "recurrence IN ('none', 'annual')");
                    table.CheckConstraint("ck_sinking_funds_target_amount", "target_amount > 0");
                    table.ForeignKey(
                        name: "fk_sinking_funds_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_sinking_funds_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "spending_limits",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    period = table.Column<string>(type: "text", nullable: false),
                    cap_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_spending_limits", x => x.id);
                    table.CheckConstraint("ck_spending_limits_cap_amount", "cap_amount > 0");
                    table.CheckConstraint("ck_spending_limits_period", "period IN ('week', 'month', 'year')");
                    table.ForeignKey(
                        name: "fk_spending_limits_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_spending_limits_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "accounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    connection_id = table.Column<Guid>(type: "uuid", nullable: true),
                    external_account_id = table.Column<string>(type: "text", nullable: true),
                    name = table.Column<string>(type: "text", nullable: false),
                    official_name = table.Column<string>(type: "text", nullable: true),
                    mask = table.Column<string>(type: "text", nullable: true),
                    type = table.Column<string>(type: "text", nullable: false),
                    subtype = table.Column<string>(type: "text", nullable: true),
                    classification = table.Column<string>(type: "text", nullable: false),
                    currency = table.Column<string>(type: "character(3)", nullable: false, defaultValueSql: "'USD'"),
                    current_balance = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    available_balance = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    credit_limit = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    balance_as_of = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    include_in_net_worth = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    include_in_budget = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    is_hidden = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_accounts", x => x.id);
                    table.CheckConstraint("ck_accounts_classification", "classification IN ('asset', 'liability')");
                    table.CheckConstraint("ck_accounts_mask", "char_length(mask) <= 4");
                    table.CheckConstraint("ck_accounts_type", "type IN ('depository', 'credit', 'loan', 'investment', 'other')");
                    table.ForeignKey(
                        name: "fk_accounts_connections_connection_id",
                        column: x => x.connection_id,
                        principalTable: "connections",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_accounts_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "account_balance_snapshots",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    snapshot_date = table.Column<DateOnly>(type: "date", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    balance = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_balance_snapshots", x => new { x.account_id, x.snapshot_date });
                    table.ForeignKey(
                        name: "fk_account_balance_snapshots_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_account_balance_snapshots_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "categorization_rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    priority = table.Column<int>(type: "integer", nullable: false),
                    match_field = table.Column<string>(type: "text", nullable: false),
                    match_type = table.Column<string>(type: "text", nullable: false),
                    match_value = table.Column<string>(type: "text", nullable: false),
                    amount_min = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    amount_max = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    category_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categorization_rules", x => x.id);
                    table.CheckConstraint("ck_categorization_rules_amount_range", "amount_min IS NULL OR amount_max IS NULL OR amount_min <= amount_max");
                    table.CheckConstraint("ck_categorization_rules_match_field", "match_field IN ('merchant', 'description')");
                    table.CheckConstraint("ck_categorization_rules_match_type", "match_type IN ('equals', 'contains', 'starts_with')");
                    table.CheckConstraint("ck_categorization_rules_match_value", "char_length(match_value) BETWEEN 1 AND 100");
                    table.ForeignKey(
                        name: "fk_categorization_rules_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_categorization_rules_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_categorization_rules_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recurring_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    direction = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    merchant_key = table.Column<string>(type: "text", nullable: true),
                    category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cadence = table.Column<string>(type: "text", nullable: false),
                    expected_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    amount_tolerance_pct = table.Column<short>(type: "smallint", nullable: false, defaultValueSql: "10"),
                    next_expected_date = table.Column<DateOnly>(type: "date", nullable: true),
                    last_seen_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false, defaultValueSql: "'suggested'"),
                    source = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recurring_items", x => x.id);
                    table.CheckConstraint("ck_recurring_items_cadence", "cadence IN ('weekly', 'biweekly', 'semimonthly', 'monthly', 'quarterly', 'annual')");
                    table.CheckConstraint("ck_recurring_items_direction", "direction IN ('income', 'expense')");
                    table.CheckConstraint("ck_recurring_items_expected_amount", "expected_amount > 0");
                    table.CheckConstraint("ck_recurring_items_source", "source IN ('detected', 'manual')");
                    table.CheckConstraint("ck_recurring_items_status", "status IN ('suggested', 'confirmed', 'dismissed')");
                    table.CheckConstraint("ck_recurring_items_tolerance", "amount_tolerance_pct BETWEEN 0 AND 50");
                    table.ForeignKey(
                        name: "fk_recurring_items_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_recurring_items_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_recurring_items_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "savings_goals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    target_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    target_date = table.Column<DateOnly>(type: "date", nullable: true),
                    progress_mode = table.Column<string>(type: "text", nullable: false),
                    linked_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    baseline_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false, defaultValueSql: "0"),
                    planned_monthly_contribution = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    status = table.Column<string>(type: "text", nullable: false, defaultValueSql: "'active'"),
                    is_emergency_fund = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_savings_goals", x => x.id);
                    table.CheckConstraint("ck_goal_link", "progress_mode <> 'account_balance' OR linked_account_id IS NOT NULL");
                    table.CheckConstraint("ck_goal_plan", "target_date IS NOT NULL OR planned_monthly_contribution IS NOT NULL");
                    table.CheckConstraint("ck_savings_goals_name", "char_length(name) <= 80");
                    table.CheckConstraint("ck_savings_goals_planned_contribution", "planned_monthly_contribution >= 0");
                    table.CheckConstraint("ck_savings_goals_progress_mode", "progress_mode IN ('account_balance', 'contributions')");
                    table.CheckConstraint("ck_savings_goals_status", "status IN ('active', 'achieved', 'archived')");
                    table.CheckConstraint("ck_savings_goals_target_amount", "target_amount > 0");
                    table.ForeignKey(
                        name: "fk_savings_goals_accounts_linked_account_id",
                        column: x => x.linked_account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_savings_goals_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    external_transaction_id = table.Column<string>(type: "text", nullable: true),
                    pending_external_id = table.Column<string>(type: "text", nullable: true),
                    import_hash = table.Column<string>(type: "text", nullable: true),
                    is_pending = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    posted_date = table.Column<DateOnly>(type: "date", nullable: false),
                    authorized_date = table.Column<DateOnly>(type: "date", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character(3)", nullable: false, defaultValueSql: "'USD'"),
                    description = table.Column<string>(type: "text", nullable: false),
                    merchant_name = table.Column<string>(type: "text", nullable: true),
                    merchant_key = table.Column<string>(type: "text", nullable: true),
                    provider_category = table.Column<string>(type: "text", nullable: true),
                    category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    category_source = table.Column<string>(type: "text", nullable: false, defaultValueSql: "'none'"),
                    recurring_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    transfer_pair_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_excluded = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_transactions", x => x.id);
                    table.CheckConstraint("ck_transactions_amount", "amount <> 0");
                    table.CheckConstraint("ck_transactions_category_source", "category_source IN ('user', 'rule', 'history', 'provider', 'none')");
                    table.CheckConstraint("ck_transactions_notes", "char_length(notes) <= 500");
                    table.ForeignKey(
                        name: "fk_transactions_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_transactions_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_transactions_recurring_items_recurring_item_id",
                        column: x => x.recurring_item_id,
                        principalTable: "recurring_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_transactions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "goal_contributions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    goal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    contribution_date = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    transaction_id = table.Column<Guid>(type: "uuid", nullable: true),
                    note = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_goal_contributions", x => x.id);
                    table.CheckConstraint("ck_goal_contributions_amount", "amount <> 0");
                    table.ForeignKey(
                        name: "fk_goal_contributions_savings_goals_goal_id",
                        column: x => x.goal_id,
                        principalTable: "savings_goals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_goal_contributions_transactions_transaction_id",
                        column: x => x.transaction_id,
                        principalTable: "transactions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_goal_contributions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "budget_styles",
                columns: new[] { "id", "code", "description", "is_default", "name", "needs_pct", "savings_pct", "sort_order", "wants_pct" },
                values: new object[,]
                {
                    { (short)1, "relaxed", "Build the habit before squeezing.", false, "Relaxed", (short)55, (short)10, (short)1, (short)35 },
                    { (short)2, "balanced", "The classic 50/30/20 rule.", true, "Balanced", (short)50, (short)20, (short)2, (short)30 },
                    { (short)3, "high_col", "Housing takes a large share; protect savings by trimming wants.", false, "High cost of living", (short)60, (short)20, (short)3, (short)20 },
                    { (short)4, "saver", "Build a down payment or emergency fund faster.", false, "Saver", (short)50, (short)30, (short)4, (short)20 },
                    { (short)5, "debt", "Savings includes extra principal above minimum payments.", false, "Debt crusher", (short)50, (short)35, (short)5, (short)15 },
                    { (short)6, "aggressive", "Maximum savings rate; requires low fixed costs.", false, "Aggressive (FIRE)", (short)45, (short)45, (short)6, (short)10 }
                });

            migrationBuilder.InsertData(
                table: "category_templates",
                columns: new[] { "code", "bucket", "kind", "name", "parent_code", "sort_order" },
                values: new object[,]
                {
                    { "debt", null, null, "Debt", null, (short)8 },
                    { "financial", null, null, "Financial", null, (short)12 },
                    { "food", null, null, "Food", null, (short)4 },
                    { "fun", null, null, "Fun", null, (short)10 },
                    { "giving", null, null, "Giving", null, (short)11 },
                    { "health", null, null, "Health", null, (short)7 },
                    { "housing", null, null, "Housing", null, (short)2 },
                    { "income", null, null, "Income", null, (short)1 },
                    { "insurance", null, null, "Insurance", null, (short)6 },
                    { "personal", null, null, "Personal", null, (short)9 },
                    { "transfers", null, null, "Transfers", null, (short)13 },
                    { "transport", null, null, "Transportation", null, (short)5 },
                    { "uncategorized", null, null, "Uncategorized", null, (short)14 },
                    { "utilities", null, null, "Utilities", null, (short)3 }
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "id", "concurrency_stamp", "name", "normalized_name" },
                values: new object[] { new Guid("0193f000-0000-7000-8000-000000000001"), "0193f000-0000-7000-8000-000000000001", "admin", "ADMIN" });

            migrationBuilder.InsertData(
                table: "category_templates",
                columns: new[] { "code", "bucket", "kind", "name", "parent_code", "sort_order" },
                values: new object[,]
                {
                    { "debt.loan_payment", "need", "fixed", "Loan Payments", "debt", (short)1 },
                    { "financial.fees", "need", "flexible", "Bank Fees", "financial", (short)1 },
                    { "financial.taxes", "need", "flexible", "Taxes", "financial", (short)2 },
                    { "food.coffee_fast_food", "want", "flexible", "Coffee & Fast Food", "food", (short)3 },
                    { "food.groceries", "need", "flexible", "Groceries", "food", (short)1 },
                    { "food.restaurants", "want", "flexible", "Restaurants", "food", (short)2 },
                    { "fun.entertainment", "want", "flexible", "Entertainment", "fun", (short)1 },
                    { "fun.subscriptions", "want", "fixed", "Subscriptions & Streaming", "fun", (short)2 },
                    { "fun.travel", "want", "flexible", "Travel", "fun", (short)3 },
                    { "giving.gifts_donations", "want", "flexible", "Gifts & Donations", "giving", (short)1 },
                    { "health.fitness", "want", "fixed", "Fitness", "health", (short)2 },
                    { "health.medical", "need", "flexible", "Medical & Pharmacy", "health", (short)1 },
                    { "housing.maintenance", "need", "flexible", "Home Maintenance", "housing", (short)2 },
                    { "housing.rent_mortgage", "need", "fixed", "Rent & Mortgage", "housing", (short)1 },
                    { "income.interest_dividends", null, "income", "Interest & Dividends", "income", (short)2 },
                    { "income.other", null, "income", "Other Income", "income", (short)3 },
                    { "income.paycheck", null, "income", "Paycheck", "income", (short)1 },
                    { "insurance.all", "need", "fixed", "Insurance", "insurance", (short)1 },
                    { "personal.care", "want", "flexible", "Personal Care", "personal", (short)3 },
                    { "personal.clothing", "want", "flexible", "Clothing", "personal", (short)2 },
                    { "personal.shopping", "want", "flexible", "Shopping", "personal", (short)1 },
                    { "transfers.credit_card_payment", null, "transfer", "Credit Card Payment", "transfers", (short)1 },
                    { "transfers.internal", null, "transfer", "Account Transfer", "transfers", (short)2 },
                    { "transport.auto_maintenance", "need", "flexible", "Auto Maintenance", "transport", (short)4 },
                    { "transport.car_payment", "need", "fixed", "Car Payment", "transport", (short)3 },
                    { "transport.fuel", "need", "flexible", "Gas & Fuel", "transport", (short)1 },
                    { "transport.parking_tolls", "need", "flexible", "Parking & Tolls", "transport", (short)5 },
                    { "transport.transit_rideshare", "need", "flexible", "Transit & Rideshare", "transport", (short)2 },
                    { "uncategorized.other", "want", "flexible", "Uncategorized", "uncategorized", (short)1 },
                    { "utilities.electric_gas", "need", "fixed", "Electric & Gas", "utilities", (short)1 },
                    { "utilities.internet", "need", "fixed", "Internet & Cable", "utilities", (short)3 },
                    { "utilities.phone", "need", "fixed", "Phone", "utilities", (short)4 },
                    { "utilities.water", "need", "fixed", "Water & Trash", "utilities", (short)2 }
                });

            migrationBuilder.InsertData(
                table: "provider_category_map",
                columns: new[] { "provider", "provider_category", "template_code" },
                values: new object[,]
                {
                    { "plaid", "BANK_FEES", "financial.fees" },
                    { "plaid", "ENTERTAINMENT", "fun.entertainment" },
                    { "plaid", "ENTERTAINMENT_TV_AND_MOVIES", "fun.subscriptions" },
                    { "plaid", "FOOD_AND_DRINK", "food.restaurants" },
                    { "plaid", "FOOD_AND_DRINK_COFFEE", "food.coffee_fast_food" },
                    { "plaid", "FOOD_AND_DRINK_FAST_FOOD", "food.coffee_fast_food" },
                    { "plaid", "FOOD_AND_DRINK_GROCERIES", "food.groceries" },
                    { "plaid", "GENERAL_MERCHANDISE", "personal.shopping" },
                    { "plaid", "GENERAL_MERCHANDISE_CLOTHING_AND_ACCESSORIES", "personal.clothing" },
                    { "plaid", "GENERAL_SERVICES", "uncategorized.other" },
                    { "plaid", "GENERAL_SERVICES_INSURANCE", "insurance.all" },
                    { "plaid", "GOVERNMENT_AND_NON_PROFIT", "giving.gifts_donations" },
                    { "plaid", "GOVERNMENT_AND_NON_PROFIT_TAX_PAYMENT", "financial.taxes" },
                    { "plaid", "HOME_IMPROVEMENT", "housing.maintenance" },
                    { "plaid", "INCOME", "income.other" },
                    { "plaid", "INCOME_DIVIDENDS", "income.interest_dividends" },
                    { "plaid", "INCOME_INTEREST_EARNED", "income.interest_dividends" },
                    { "plaid", "INCOME_WAGES", "income.paycheck" },
                    { "plaid", "LOAN_PAYMENTS", "debt.loan_payment" },
                    { "plaid", "LOAN_PAYMENTS_CAR_PAYMENT", "transport.car_payment" },
                    { "plaid", "LOAN_PAYMENTS_CREDIT_CARD_PAYMENT", "transfers.credit_card_payment" },
                    { "plaid", "LOAN_PAYMENTS_MORTGAGE_PAYMENT", "housing.rent_mortgage" },
                    { "plaid", "MEDICAL", "health.medical" },
                    { "plaid", "PERSONAL_CARE", "personal.care" },
                    { "plaid", "PERSONAL_CARE_GYMS_AND_FITNESS_CENTERS", "health.fitness" },
                    { "plaid", "RENT_AND_UTILITIES", "utilities.electric_gas" },
                    { "plaid", "RENT_AND_UTILITIES_GAS_AND_ELECTRICITY", "utilities.electric_gas" },
                    { "plaid", "RENT_AND_UTILITIES_INTERNET_AND_CABLE", "utilities.internet" },
                    { "plaid", "RENT_AND_UTILITIES_RENT", "housing.rent_mortgage" },
                    { "plaid", "RENT_AND_UTILITIES_SEWAGE_AND_WASTE_MANAGEMENT", "utilities.water" },
                    { "plaid", "RENT_AND_UTILITIES_TELEPHONE", "utilities.phone" },
                    { "plaid", "RENT_AND_UTILITIES_WATER", "utilities.water" },
                    { "plaid", "TRANSFER_IN", "transfers.internal" },
                    { "plaid", "TRANSFER_OUT", "transfers.internal" },
                    { "plaid", "TRANSPORTATION", "transport.transit_rideshare" },
                    { "plaid", "TRANSPORTATION_GAS", "transport.fuel" },
                    { "plaid", "TRANSPORTATION_PARKING", "transport.parking_tolls" },
                    { "plaid", "TRANSPORTATION_TOLLS", "transport.parking_tolls" },
                    { "plaid", "TRAVEL", "fun.travel" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_snapshots_user_date",
                table: "account_balance_snapshots",
                columns: new[] { "user_id", "snapshot_date" });

            migrationBuilder.CreateIndex(
                name: "ix_accounts_user",
                table: "accounts",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_accounts_external",
                table: "accounts",
                columns: new[] { "connection_id", "external_account_id" },
                unique: true,
                filter: "connection_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_audit_email_time",
                table: "audit_events",
                columns: new[] { "attempted_email", "created_at" },
                descending: new[] { false, true },
                filter: "event_type = 'login_attempt'");

            migrationBuilder.CreateIndex(
                name: "ix_audit_ip_time",
                table: "audit_events",
                columns: new[] { "ip_address", "created_at" },
                descending: new[] { false, true },
                filter: "event_type = 'login_attempt'");

            migrationBuilder.CreateIndex(
                name: "ix_audit_user_time",
                table: "audit_events",
                columns: new[] { "user_id", "created_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ux_budget_months",
                table: "budget_months",
                columns: new[] { "user_id", "month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_budget_styles_code",
                table: "budget_styles",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_budget_styles_default",
                table: "budget_styles",
                column: "is_default",
                unique: true,
                filter: "is_default");

            migrationBuilder.CreateIndex(
                name: "ux_categories_template",
                table: "categories",
                columns: new[] { "user_id", "template_code" },
                unique: true,
                filter: "template_code IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_rules_user_priority",
                table: "categorization_rules",
                columns: new[] { "user_id", "priority" },
                filter: "is_active");

            migrationBuilder.CreateIndex(
                name: "ux_category_budgets",
                table: "category_budgets",
                columns: new[] { "budget_month_id", "category_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_connections_user",
                table: "connections",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_connections_item",
                table: "connections",
                columns: new[] { "provider", "environment", "external_item_id" },
                unique: true,
                filter: "external_item_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_connections_user_institution",
                table: "connections",
                columns: new[] { "user_id", "provider", "environment", "institution_id" },
                unique: true,
                filter: "status <> 'disconnected' AND institution_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_contrib_goal_date",
                table: "goal_contributions",
                columns: new[] { "goal_id", "contribution_date" });

            migrationBuilder.CreateIndex(
                name: "ix_job_runs_name_started",
                table: "job_runs",
                columns: new[] { "job_name", "started_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_recurring_user_status",
                table: "recurring_items",
                columns: new[] { "user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_recurring_detected",
                table: "recurring_items",
                columns: new[] { "user_id", "direction", "merchant_key", "cadence" },
                unique: true,
                filter: "source = 'detected' AND merchant_key IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_role_claims_role_id",
                table: "role_claims",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ux_roles_normalized_name",
                table: "roles",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_goals_user_status",
                table: "savings_goals",
                columns: new[] { "user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_sinking_funds_category",
                table: "sinking_funds",
                column: "category_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tx_account_date",
                table: "transactions",
                columns: new[] { "account_id", "posted_date" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_tx_user_category_date",
                table: "transactions",
                columns: new[] { "user_id", "category_id", "posted_date" });

            migrationBuilder.CreateIndex(
                name: "ix_tx_user_date",
                table: "transactions",
                columns: new[] { "user_id", "posted_date" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_tx_user_merchant",
                table: "transactions",
                columns: new[] { "user_id", "merchant_key" },
                filter: "merchant_key IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_tx_external",
                table: "transactions",
                columns: new[] { "account_id", "external_transaction_id" },
                unique: true,
                filter: "external_transaction_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_tx_import",
                table: "transactions",
                columns: new[] { "account_id", "import_hash" },
                unique: true,
                filter: "import_hash IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_user_claims_user_id",
                table: "user_claims",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_logins_user_id",
                table: "user_logins",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_role_id",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ux_users_normalized_email",
                table: "users",
                column: "normalized_email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_users_normalized_user_name",
                table: "users",
                column: "normalized_user_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_webhook_events_dedupe",
                table: "webhook_events",
                columns: new[] { "provider", "dedupe_key" },
                unique: true);

            // BLU-002 §3.7: expression index on lower(name); not expressible in the EF model.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_categories_name ON categories (user_id, parent_id, lower(name)) WHERE NOT is_archived;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_categories_name;");

            migrationBuilder.DropTable(
                name: "account_balance_snapshots");

            migrationBuilder.DropTable(
                name: "audit_events");

            migrationBuilder.DropTable(
                name: "budget_profiles");

            migrationBuilder.DropTable(
                name: "categorization_rules");

            migrationBuilder.DropTable(
                name: "category_budgets");

            migrationBuilder.DropTable(
                name: "data_protection_keys");

            migrationBuilder.DropTable(
                name: "goal_contributions");

            migrationBuilder.DropTable(
                name: "idempotency_keys");

            migrationBuilder.DropTable(
                name: "job_runs");

            migrationBuilder.DropTable(
                name: "provider_category_map");

            migrationBuilder.DropTable(
                name: "role_claims");

            migrationBuilder.DropTable(
                name: "sinking_funds");

            migrationBuilder.DropTable(
                name: "spending_limits");

            migrationBuilder.DropTable(
                name: "user_claims");

            migrationBuilder.DropTable(
                name: "user_logins");

            migrationBuilder.DropTable(
                name: "user_roles");

            migrationBuilder.DropTable(
                name: "user_tokens");

            migrationBuilder.DropTable(
                name: "webhook_events");

            migrationBuilder.DropTable(
                name: "budget_styles");

            migrationBuilder.DropTable(
                name: "budget_months");

            migrationBuilder.DropTable(
                name: "savings_goals");

            migrationBuilder.DropTable(
                name: "transactions");

            migrationBuilder.DropTable(
                name: "category_templates");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "recurring_items");

            migrationBuilder.DropTable(
                name: "accounts");

            migrationBuilder.DropTable(
                name: "categories");

            migrationBuilder.DropTable(
                name: "connections");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
