using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kiikiiworld.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameLegacyPhotoFiles : Migration
    {
        private const string LegacyS3Prefix = "https://kiikiiworld-serverless-prd-image.s3.eu-central-1.amazonaws.com/";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The files in import_data/photos were renamed to old_N; point databases seeded
            // before the rename at the new names so LegacyPhotoImport can still find them.
            foreach (var (oldName, newName) in Renames)
                migrationBuilder.Sql(Update(oldName, newName));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (oldName, newName) in Renames)
                migrationBuilder.Sql(Update(newName, oldName));
        }

        // Only touches rows still pointing at S3; already imported photos have local urls.
        private static string Update(string from, string to) =>
            $"UPDATE Media SET Url = '{LegacyS3Prefix}{to}' WHERE Url = '{LegacyS3Prefix}{from}';";

        private static readonly (string OldName, string NewName)[] Renames =
        [
            ("14.jpg", "old_1.jpg"),
            ("13.jpg", "old_2.jpg"),
            ("15.jpg", "old_3.jpg"),
            ("8.jpg", "old_4.jpg"),
            ("16.jpg", "old_5.jpg"),
            ("10.jpg", "old_6.jpg"),
            ("9.jpg", "old_7.jpg"),
            ("7.jpg", "old_8.jpg"),
            ("11.jpg", "old_9.jpg"),
            ("12.jpg", "old_10.jpg"),
            ("17.jpg", "old_11.jpg"),
            ("3.jpg", "old_12.jpg"),
            ("4.jpg", "old_13.jpg"),
            ("18.jpg", "old_14.jpg"),
            ("2.jpg", "old_15.jpg"),
            ("20.png", "old_16.png"),
            ("19.png", "old_17.png"),
            ("21.jpg", "old_18.jpg"),
            ("5.jpg", "old_19.jpg"),
            ("28.jpg", "old_20.jpg"),
            ("24.jpg", "old_21.jpg"),
            ("30.png", "old_22.png"),
            ("25.png", "old_23.png"),
            ("27.png", "old_24.png"),
            ("22.jpg", "old_25.jpg"),
            ("26.jpg", "old_26.jpg"),
            ("23.jpg", "old_27.jpg"),
            ("43.jpg", "old_28.jpg"),
            ("31.jpg", "old_29.jpg"),
            ("1.jpg", "old_30.jpg"),
            ("44.jpg", "old_31.jpg"),
            ("33.jpg", "old_32.jpg"),
            ("32.jpg", "old_33.jpg"),
            ("34.png", "old_34.png"),
            ("35.jpg", "old_35.jpg"),
            ("36.jpg", "old_36.jpg"),
            ("37.png", "old_37.png"),
            ("39.png", "old_38.png"),
            ("38.png", "old_39.png"),
            ("40.png", "old_40.png"),
            ("41.jpg", "old_41.jpg"),
            ("42.jpg", "old_42.jpg"),
            ("1000027236.jpg", "old_43.jpg"),
            ("46.JPG", "old_44.jpg"),
            ("P1000120_tiny.jpg", "old_45.jpg"),
            ("P1000133_tiny.jpg", "old_46.jpg"),
            ("P1050268%202.JPG", "old_47.jpg"),
            ("P1020356-edit-large.jpg", "old_48.jpg"),
            ("P1020311-edit-crop-sml.jpg", "old_49.jpg"),
            ("avarage-medival-coif-user.png", "old_50.png"),
            ("P1020286-edit-sml.jpg", "old_51.jpg"),
            ("primordial-scream-cow-crop-2.jpg", "old_52.jpg"),
            ("Screenshot%202025-04-29%20at%2015.10.31.png", "old_53.png"),
            ("P1020620-edit.jpg", "old_54.jpg"),
            ("P1020678-crop.jpg", "old_55.jpg"),
            ("1000032202.jpg", "old_56.jpg"),
            ("1000036502.jpg", "old_57.jpg"),
            ("1000036503.jpg", "old_58.jpg"),
            ("00-dark-edit.jpg", "old_59.jpg"),
            ("00-P1030118-edit.jpg", "old_60.jpg"),
            ("autumn.jpg", "old_61.jpg"),
            ("P1030283-vibrant-crop.jpg", "old_62.jpg"),
        ];
    }
}
