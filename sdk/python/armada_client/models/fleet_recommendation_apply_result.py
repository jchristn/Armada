from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.fleet import Fleet
    from ..models.fleet_recommendation_assignment import FleetRecommendationAssignment
    from ..models.vessel_import_batch import VesselImportBatch


T = TypeVar("T", bound="FleetRecommendationApplyResult")

_WIRE_NAMES = camel_names(
    "BatchId",
    "Fleets",
    "CreatedFleetIds",
    "Assignments",
    "Batch",
)


@_attrs_define
class FleetRecommendationApplyResult:
    """
    Attributes:
        batch_id (str):
        fleets (list[Fleet]):
        created_fleet_ids (list[str]):
        assignments (list[FleetRecommendationAssignment]):
        batch (None | Unset | VesselImportBatch):
    """

    batch_id: str
    fleets: list[Fleet]
    created_fleet_ids: list[str]
    assignments: list[FleetRecommendationAssignment]
    batch: None | Unset | VesselImportBatch = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.vessel_import_batch import VesselImportBatch  # noqa: PLC0415

        batch_id = self.batch_id

        fleets = []
        for fleets_item_data in self.fleets:
            fleets_item = fleets_item_data.to_dict()
            fleets.append(fleets_item)

        created_fleet_ids = self.created_fleet_ids

        assignments = []
        for assignments_item_data in self.assignments:
            assignments_item = assignments_item_data.to_dict()
            assignments.append(assignments_item)

        batch: dict[str, Any] | None | Unset
        if isinstance(self.batch, Unset):
            batch = UNSET
        elif isinstance(self.batch, VesselImportBatch):
            batch = self.batch.to_dict()
        else:
            batch = self.batch

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BatchId": batch_id,
                "Fleets": fleets,
                "CreatedFleetIds": created_fleet_ids,
                "Assignments": assignments,
            }
        )
        if batch is not UNSET:
            field_dict["Batch"] = batch

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.fleet import Fleet  # noqa: PLC0415
        from ..models.fleet_recommendation_assignment import FleetRecommendationAssignment  # noqa: PLC0415
        from ..models.vessel_import_batch import VesselImportBatch  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        batch_id = d.pop("BatchId")

        fleets = []
        _fleets = d.pop("Fleets")
        for fleets_item_data in _fleets:
            fleets_item = Fleet.from_dict(fleets_item_data)

            fleets.append(fleets_item)

        created_fleet_ids = cast(list[str], d.pop("CreatedFleetIds"))

        assignments = []
        _assignments = d.pop("Assignments")
        for assignments_item_data in _assignments:
            assignments_item = FleetRecommendationAssignment.from_dict(assignments_item_data)

            assignments.append(assignments_item)

        def _parse_batch(data: object) -> None | Unset | VesselImportBatch:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                batch_type_0 = VesselImportBatch.from_dict(data)

                return batch_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VesselImportBatch, data)

        batch = _parse_batch(d.pop("Batch", UNSET))

        fleet_recommendation_apply_result = cls(
            batch_id=batch_id,
            fleets=fleets,
            created_fleet_ids=created_fleet_ids,
            assignments=assignments,
            batch=batch,
        )

        fleet_recommendation_apply_result.additional_properties = d
        return fleet_recommendation_apply_result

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
