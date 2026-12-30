using System.Text.Json.Serialization;

namespace SeconSbtiBackend.Authorization;

/// <summary>
/// All available permissions in the system.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<Permission>))]
public enum Permission
{
    /// <summary>Import supplier invoices from a Visma general ledger (huvudbok) export, any account.</summary>
    ImportVismaGoods,

    /// <summary>Import purchased services from a Visma income statement (resultatrapport) export.</summary>
    ImportVismaServices,

    /// <summary>Import material lines from Mobigo.</summary>
    ImportMobigo,

    /// <summary>Create, edit, delete roles and choose which permissions they give. Assign roles to users.</summary>
    ManageRoles,

    /// <summary>Create, edit and delete users, and set or remove their passwords.</summary>
    ManageUsers,

    /// <summary>Read purchased goods and services in Scope 3.1.</summary>
    ReadPurchasedGoodsAndServices,

    /// <summary>Create and edit purchased goods and services in Scope 3.1.</summary>
    WritePurchasedGoodsAndServices,

    /// <summary>Read sold products, product groups and material lines in Scope 3.11.</summary>
    ReadSoldProductUsage,

    /// <summary>Create, edit and delete sold products and material lines in Scope 3.11.</summary>
    WriteSoldProductUsage,

    /// <summary>Create, rename and delete product groups. Meant for the CEO only.</summary>
    ManageProductGroups,

    /// <summary>Read sold products and material lines in Scope 3.12.</summary>
    ReadSoldProductEndOfLife,

    /// <summary>Edit material lines in Scope 3.12.</summary>
    WriteSoldProductEndOfLife,

    /// <summary>View the list of previous imports.</summary>
    ViewImports,

    /// <summary>Revert previous imports. Give together with ViewImports, since reverting is done from the list.</summary>
    ManageImports,

    /// <summary>Choose which Visma accounts count as purchased services, and the service category each is reported in.</summary>
    ManageServiceAccounts,

    /// <summary>Read vehicles.</summary>
    ReadVehicles,

    /// <summary>Register vehicles.</summary>
    WriteVehicles,

    /// <summary>Read and create materials in the shared material catalogue.</summary>
    ManageMaterials
}