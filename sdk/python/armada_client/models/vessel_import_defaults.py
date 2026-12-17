from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.landing_mode_enum import LandingModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselImportDefaults")

_WIRE_NAMES = camel_names(
    "DefaultPipelineId",
    "LandingMode",
)


@_attrs_define
class VesselImportDefaults:
    """
    Attributes:
        default_pipeline_id (None | str | Unset):
        landing_mode (LandingModeEnum | None | Unset):
    """

    default_pipeline_id: None | str | Unset = UNSET
    landing_mode: LandingModeEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        default_pipeline_id: None | str | Unset
        if isinstance(self.default_pipeline_id, Unset):
            default_pipeline_id = UNSET
        else:
            default_pipeline_id = self.default_pipeline_id

        landing_mode: None | str | Unset
        if isinstance(self.landing_mode, Unset):
            landing_mode = UNSET
        elif isinstance(self.landing_mode, LandingModeEnum):
            landing_mode = self.landing_mode.value
        else:
            landing_mode = self.landing_mode

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if default_pipeline_id is not UNSET:
            field_dict["DefaultPipelineId"] = default_pipeline_id
        if landing_mode is not UNSET:
            field_dict["LandingMode"] = landing_mode

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_default_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default_pipeline_id = _parse_default_pipeline_id(d.pop("DefaultPipelineId", UNSET))

        def _parse_landing_mode(data: object) -> LandingModeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                landing_mode_type_0 = LandingModeEnum(data)

                return landing_mode_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(LandingModeEnum | None | Unset, data)

        landing_mode = _parse_landing_mode(d.pop("LandingMode", UNSET))

        vessel_import_defaults = cls(
            default_pipeline_id=default_pipeline_id,
            landing_mode=landing_mode,
        )

        vessel_import_defaults.additional_properties = d
        return vessel_import_defaults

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
