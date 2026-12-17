from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.vessel_cleanup_inventory import VesselCleanupInventory
    from ..models.vessel_cleanup_item_result import VesselCleanupItemResult


T = TypeVar("T", bound="VesselCleanupResult")

_WIRE_NAMES = camel_names(
    "Results",
    "Deleted",
    "Skipped",
    "Failed",
    "Inventory",
)


@_attrs_define
class VesselCleanupResult:
    """
    Attributes:
        results (list[VesselCleanupItemResult]):
        deleted (int):
        skipped (int):
        failed (int):
        inventory (VesselCleanupInventory):
    """

    results: list[VesselCleanupItemResult]
    deleted: int
    skipped: int
    failed: int
    inventory: VesselCleanupInventory
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        results = []
        for results_item_data in self.results:
            results_item = results_item_data.to_dict()
            results.append(results_item)

        deleted = self.deleted

        skipped = self.skipped

        failed = self.failed

        inventory = self.inventory.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Results": results,
                "Deleted": deleted,
                "Skipped": skipped,
                "Failed": failed,
                "Inventory": inventory,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.vessel_cleanup_inventory import VesselCleanupInventory  # noqa: PLC0415
        from ..models.vessel_cleanup_item_result import VesselCleanupItemResult  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        results = []
        _results = d.pop("Results")
        for results_item_data in _results:
            results_item = VesselCleanupItemResult.from_dict(results_item_data)

            results.append(results_item)

        deleted = d.pop("Deleted")

        skipped = d.pop("Skipped")

        failed = d.pop("Failed")

        inventory = VesselCleanupInventory.from_dict(d.pop("Inventory"))

        vessel_cleanup_result = cls(
            results=results,
            deleted=deleted,
            skipped=skipped,
            failed=failed,
            inventory=inventory,
        )

        vessel_cleanup_result.additional_properties = d
        return vessel_cleanup_result

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
