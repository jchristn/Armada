from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselHealthEvaluateRequest")

_WIRE_NAMES = camel_names(
    "VesselIds",
    "FleetId",
    "Force",
)


@_attrs_define
class VesselHealthEvaluateRequest:
    """
    Attributes:
        vessel_ids (list[str] | None | Unset):
        fleet_id (None | str | Unset):
        force (bool | None | Unset):
    """

    vessel_ids: list[str] | None | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    force: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_ids: list[str] | None | Unset
        if isinstance(self.vessel_ids, Unset):
            vessel_ids = UNSET
        elif isinstance(self.vessel_ids, list):
            vessel_ids = self.vessel_ids

        else:
            vessel_ids = self.vessel_ids

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        force: bool | None | Unset
        if isinstance(self.force, Unset):
            force = UNSET
        else:
            force = self.force

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if vessel_ids is not UNSET:
            field_dict["VesselIds"] = vessel_ids
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if force is not UNSET:
            field_dict["Force"] = force

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_vessel_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                vessel_ids_type_0 = cast(list[str], data)

                return vessel_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        vessel_ids = _parse_vessel_ids(d.pop("VesselIds", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_force(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        force = _parse_force(d.pop("Force", UNSET))

        vessel_health_evaluate_request = cls(
            vessel_ids=vessel_ids,
            fleet_id=fleet_id,
            force=force,
        )

        vessel_health_evaluate_request.additional_properties = d
        return vessel_health_evaluate_request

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
