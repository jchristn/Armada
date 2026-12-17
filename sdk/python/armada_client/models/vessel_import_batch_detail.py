from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.vessel_import_batch import VesselImportBatch
    from ..models.vessel_import_fleet_recommendation import VesselImportFleetRecommendation
    from ..models.vessel_import_hint import VesselImportHint
    from ..models.vessel_import_item import VesselImportItem


T = TypeVar("T", bound="VesselImportBatchDetail")

_WIRE_NAMES = camel_names(
    "Batch",
    "Items",
    "Hints",
    "FleetRecommendations",
)


@_attrs_define
class VesselImportBatchDetail:
    """
    Attributes:
        batch (VesselImportBatch):
        items (list[VesselImportItem]):
        hints (list[VesselImportHint]):
        fleet_recommendations (list[VesselImportFleetRecommendation]):
    """

    batch: VesselImportBatch
    items: list[VesselImportItem]
    hints: list[VesselImportHint]
    fleet_recommendations: list[VesselImportFleetRecommendation]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        batch = self.batch.to_dict()

        items = []
        for items_item_data in self.items:
            items_item = items_item_data.to_dict()
            items.append(items_item)

        hints = []
        for hints_item_data in self.hints:
            hints_item = hints_item_data.to_dict()
            hints.append(hints_item)

        fleet_recommendations = []
        for fleet_recommendations_item_data in self.fleet_recommendations:
            fleet_recommendations_item = fleet_recommendations_item_data.to_dict()
            fleet_recommendations.append(fleet_recommendations_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Batch": batch,
                "Items": items,
                "Hints": hints,
                "FleetRecommendations": fleet_recommendations,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.vessel_import_batch import VesselImportBatch  # noqa: PLC0415
        from ..models.vessel_import_fleet_recommendation import VesselImportFleetRecommendation  # noqa: PLC0415
        from ..models.vessel_import_hint import VesselImportHint  # noqa: PLC0415
        from ..models.vessel_import_item import VesselImportItem  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        batch = VesselImportBatch.from_dict(d.pop("Batch"))

        items = []
        _items = d.pop("Items")
        for items_item_data in _items:
            items_item = VesselImportItem.from_dict(items_item_data)

            items.append(items_item)

        hints = []
        _hints = d.pop("Hints")
        for hints_item_data in _hints:
            hints_item = VesselImportHint.from_dict(hints_item_data)

            hints.append(hints_item)

        fleet_recommendations = []
        _fleet_recommendations = d.pop("FleetRecommendations")
        for fleet_recommendations_item_data in _fleet_recommendations:
            fleet_recommendations_item = VesselImportFleetRecommendation.from_dict(fleet_recommendations_item_data)

            fleet_recommendations.append(fleet_recommendations_item)

        vessel_import_batch_detail = cls(
            batch=batch,
            items=items,
            hints=hints,
            fleet_recommendations=fleet_recommendations,
        )

        vessel_import_batch_detail.additional_properties = d
        return vessel_import_batch_detail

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
