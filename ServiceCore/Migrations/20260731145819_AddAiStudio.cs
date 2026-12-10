using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceCore.Migrations
{
    /// <inheritdoc />
    public partial class AddAiStudio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "ProjectTasks",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatorId",
                table: "Projects",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Projects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AiStudioSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiStudioSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProjectExecutiveMembers",
                columns: table => new
                {
                    ExecutiveMembersId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectExecutiveMembers", x => new { x.ExecutiveMembersId, x.ProjectId });
                    table.ForeignKey(
                        name: "FK_ProjectExecutiveMembers_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectExecutiveMembers_Users_ExecutiveMembersId",
                        column: x => x.ExecutiveMembersId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectFollowUpMembers",
                columns: table => new
                {
                    FollowUpMembersId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectFollowUpMembers", x => new { x.FollowUpMembersId, x.ProjectId });
                    table.ForeignKey(
                        name: "FK_ProjectFollowUpMembers_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectFollowUpMembers_Users_FollowUpMembersId",
                        column: x => x.FollowUpMembersId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaskExecutiveMembers",
                columns: table => new
                {
                    ExecutiveMembersId = table.Column<int>(type: "int", nullable: false),
                    ProjectTaskId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskExecutiveMembers", x => new { x.ExecutiveMembersId, x.ProjectTaskId });
                    table.ForeignKey(
                        name: "FK_TaskExecutiveMembers_ProjectTasks_ProjectTaskId",
                        column: x => x.ProjectTaskId,
                        principalTable: "ProjectTasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TaskExecutiveMembers_Users_ExecutiveMembersId",
                        column: x => x.ExecutiveMembersId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaskFollowUpMembers",
                columns: table => new
                {
                    FollowUpMembersId = table.Column<int>(type: "int", nullable: false),
                    ProjectTaskId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskFollowUpMembers", x => new { x.FollowUpMembersId, x.ProjectTaskId });
                    table.ForeignKey(
                        name: "FK_TaskFollowUpMembers_ProjectTasks_ProjectTaskId",
                        column: x => x.ProjectTaskId,
                        principalTable: "ProjectTasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TaskFollowUpMembers_Users_FollowUpMembersId",
                        column: x => x.FollowUpMembersId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AiStudioMessages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Prompt = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ImageDataUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InputImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Mode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiStudioMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiStudioMessages_AiStudioSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "AiStudioSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Projects_CreatorId",
                table: "Projects",
                column: "CreatorId");

            migrationBuilder.CreateIndex(
                name: "IX_AiStudioMessages_SessionId",
                table: "AiStudioMessages",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectExecutiveMembers_ProjectId",
                table: "ProjectExecutiveMembers",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFollowUpMembers_ProjectId",
                table: "ProjectFollowUpMembers",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskExecutiveMembers_ProjectTaskId",
                table: "TaskExecutiveMembers",
                column: "ProjectTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskFollowUpMembers_ProjectTaskId",
                table: "TaskFollowUpMembers",
                column: "ProjectTaskId");

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_Users_CreatorId",
                table: "Projects",
                column: "CreatorId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Projects_Users_CreatorId",
                table: "Projects");

            migrationBuilder.DropTable(
                name: "AiStudioMessages");

            migrationBuilder.DropTable(
                name: "ProjectExecutiveMembers");

            migrationBuilder.DropTable(
                name: "ProjectFollowUpMembers");

            migrationBuilder.DropTable(
                name: "TaskExecutiveMembers");

            migrationBuilder.DropTable(
                name: "TaskFollowUpMembers");

            migrationBuilder.DropTable(
                name: "AiStudioSessions");

            migrationBuilder.DropIndex(
                name: "IX_Projects_CreatorId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "ProjectTasks");

            migrationBuilder.DropColumn(
                name: "CreatorId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Projects");
        }
    }
}
