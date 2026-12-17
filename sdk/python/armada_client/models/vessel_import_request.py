from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.vessel_import_categorization_request import VesselImportCategorizationRequest
    from ..models.vessel_import_defaults import VesselImportDefaults


T = TypeVar("T", bound="VesselImportRequest")

_WIRE_NAMES = camel_names(
    "BatchId",
    "Paths",
    "FleetId",
    "Defaults",
    "Categorization",
)


@_attrs_define
class VesselImportRequest:
    """
    Attributes:
        batch_id (str | Unset):
        paths (list[str] | Unset):
        fleet_id (None | str | Unset):
        defaults (None | Unset | VesselImportDefaults):
        categorization (None | Unset | VesselImportCategorizationRequest):
    """

    batch_id: str | Unset = UNSET
    paths: list[str] | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    defaults: None | Unset | VesselImportDefaults = UNSET
    categorization: None | Unset | VesselImportCategorizationRequest = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.vessel_import_categorization_request import VesselImportCategorizationRequest  # noqa: PLC0415
        from ..models.vessel_import_defaults import VesselImportDefaults  # noqa: PLC0415

        batch_id = self.batch_id

        paths: list[str] | Unset = UNSET
        if not isinstance(self.paths, Unset):
            paths = self.paths

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        defaults: dict[str, Any] | None | Unset
        if isinstance(self.defaults, Unset):
            defaults = UNSET
        elif isinstance(self.defaults, VesselImportDefaults):
            defaults = self.defaults.to_dict()
        else:
            defaults = self.defaults

        categorization: dict[str, Any] | None | Unset
        if isinstance(self.categorization, Unset):
            categorization = UNSET
        elif isinstance(self.categorization, VesselImportCategorizationRequest):
            categorization = self.categorization.to_dict()
        else:
            categorization = self.categorization

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if batch_id is not UNSET:
            field_dict["BatchId"] = batch_id
        if paths is not UNSET:
            field_dict["Paths"] = paths
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if defaults is not UNSET:
            field_dict["Defaults"] = defaults
        if categorization is not UNSET:
            field_dict["Categorization"] = categorization

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.vessel_import_categorization_request import VesselImportCategorizationRequest  # noqa: PLC0415
        from ..models.vessel_import_defaults import VesselImportDefaults  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        batch_id = d.pop("BatchId", UNSET)

        paths = cast(list[str], d.pop("Paths", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_defaults(data: object) -> None | Unset | VesselImportDefaults:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                defaults_type_0 = VesselImportDefaults.from_dict(data)

                return defaults_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VesselImportDefaults, data)

        defaults = _parse_defaults(d.pop("Defaults", UNSET))

        def _parse_categorization(data: object) -> None | Unset | VesselImportCategorizationRequest:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                categorization_type_0 = VesselImportCategorizationRequest.from_dict(data)

                return categorization_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VesselImportCategorizationRequest, data)

        categorization = _parse_categorization(d.pop("Categorization", UNSET))

        vessel_import_request = cls(
            batch_id=batch_id,
            paths=paths,
            fleet_id=fleet_id,
            defaults=defaults,
            categorization=categorization,
        )

        vessel_import_request.additional_properties = d
        return vessel_import_request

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
