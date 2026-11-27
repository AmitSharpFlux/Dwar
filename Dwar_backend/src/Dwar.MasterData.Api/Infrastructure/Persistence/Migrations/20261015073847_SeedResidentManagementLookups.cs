using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.MasterData.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedResidentManagementLookups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
INSERT INTO lookup_types (id,code,name,description,is_active,created_at) VALUES
('50000000-0000-0000-0000-000000000001','UNIT_TYPE','Unit Type','Residential unit types',true,now()),
('50000000-0000-0000-0000-000000000002','OCCUPANCY_STATUS','Occupancy Status','Unit occupancy statuses',true,now()),
('50000000-0000-0000-0000-000000000003','RESIDENT_TYPE','Resident Type','Resident profile types',true,now()),
('50000000-0000-0000-0000-000000000004','RESIDENT_RELATIONSHIP','Resident Relationship','Resident to unit relationships',true,now()),
('50000000-0000-0000-0000-000000000005','RESIDENT_APPROVAL_STATUS','Resident Approval Status','Resident Community approval workflow',true,now()) ON CONFLICT (code) DO NOTHING;
INSERT INTO lookup_values (id,lookup_type_id,code,label,sort_order,is_active,created_at) VALUES
('51000000-0000-0000-0000-000000000011','50000000-0000-0000-0000-000000000001','APARTMENT','Apartment',1,true,now()),('51000000-0000-0000-0000-000000000012','50000000-0000-0000-0000-000000000001','VILLA','Villa',2,true,now()),('51000000-0000-0000-0000-000000000013','50000000-0000-0000-0000-000000000001','INDEPENDENT_HOUSE','Independent House',3,true,now()),('51000000-0000-0000-0000-000000000014','50000000-0000-0000-0000-000000000001','OTHER','Other',4,true,now()),
('51000000-0000-0000-0000-000000000021','50000000-0000-0000-0000-000000000002','OCCUPIED','Occupied',1,true,now()),('51000000-0000-0000-0000-000000000022','50000000-0000-0000-0000-000000000002','VACANT','Vacant',2,true,now()),('51000000-0000-0000-0000-000000000023','50000000-0000-0000-0000-000000000002','UNDER_MAINTENANCE','Under Maintenance',3,true,now()),
('51000000-0000-0000-0000-000000000031','50000000-0000-0000-0000-000000000003','OWNER','Owner',1,true,now()),('51000000-0000-0000-0000-000000000032','50000000-0000-0000-0000-000000000003','TENANT','Tenant',2,true,now()),('51000000-0000-0000-0000-000000000033','50000000-0000-0000-0000-000000000003','FAMILY_MEMBER','Family Member',3,true,now()),('51000000-0000-0000-0000-000000000034','50000000-0000-0000-0000-000000000003','OTHER','Other',4,true,now()),
('51000000-0000-0000-0000-000000000041','50000000-0000-0000-0000-000000000005','PENDING','Pending',1,true,now()),('51000000-0000-0000-0000-000000000042','50000000-0000-0000-0000-000000000005','APPROVED','Approved',2,true,now()),('51000000-0000-0000-0000-000000000043','50000000-0000-0000-0000-000000000005','REJECTED','Rejected',3,true,now()),('51000000-0000-0000-0000-000000000044','50000000-0000-0000-0000-000000000005','INACTIVE','Inactive',4,true,now()),
('51000000-0000-0000-0000-000000000051','50000000-0000-0000-0000-000000000004','OWNER','Owner',1,true,now()),('51000000-0000-0000-0000-000000000052','50000000-0000-0000-0000-000000000004','TENANT','Tenant',2,true,now()),('51000000-0000-0000-0000-000000000053','50000000-0000-0000-0000-000000000004','SPOUSE','Spouse',3,true,now()),('51000000-0000-0000-0000-000000000054','50000000-0000-0000-0000-000000000004','CHILD','Child',4,true,now()),('51000000-0000-0000-0000-000000000055','50000000-0000-0000-0000-000000000004','PARENT','Parent',5,true,now()),('51000000-0000-0000-0000-000000000056','50000000-0000-0000-0000-000000000004','OTHER','Other',6,true,now()) ON CONFLICT (lookup_type_id,code) DO NOTHING;
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM lookup_values WHERE id::text LIKE '51000000-%'; DELETE FROM lookup_types WHERE id::text LIKE '50000000-%';");
        }
    }
}
