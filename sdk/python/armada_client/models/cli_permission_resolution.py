from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.cli_permission_fallback_reason_enum import CliPermissionFallbackReasonEnum
from ..models.cli_permission_policy_enum import CliPermissionPolicyEnum
from ..models.cli_permission_policy_source_enum import CliPermissionPolicySourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CliPermissionResolution")

_WIRE_NAMES = camel_names(
    "Requested",
    "Effective",
    "Source",
    "Note",
    "FallbackReason",
)


@_attrs_define
class CliPermissionResolution:
    """
    Attributes:
        requested (CliPermissionPolicyEnum):
        effective (CliPermissionPolicyEnum):
        source (CliPermissionPolicySourceEnum):
        note (str):
        fallback_reason (CliPermissionFallbackReasonEnum | None | Unset):
    """

    requested: CliPermissionPolicyEnum
    effective: CliPermissionPolicyEnum
    source: CliPermissionPolicySourceEnum
    note: str
    fallback_reason: CliPermissionFallbackReasonEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        requested = self.requested.value

        effective = self.effective.value

        source = self.source.value

        note = self.note

        fallback_reason: None | str | Unset
        if isinstance(self.fallback_reason, Unset):
            fallback_reason = UNSET
        elif isinstance(self.fallback_reason, CliPermissionFallbackReasonEnum):
            fallback_reason = self.fallback_reason.value
        else:
            fallback_reason = self.fallback_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Requested": requested,
                "Effective": effective,
                "Source": source,
                "Note": note,
            }
        )
        if fallback_reason is not UNSET:
            field_dict["FallbackReason"] = fallback_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        requested = CliPermissionPolicyEnum(d.pop("Requested"))

        effective = CliPermissionPolicyEnum(d.pop("Effective"))

        source = CliPermissionPolicySourceEnum(d.pop("Source"))

        note = d.pop("Note")

        def _parse_fallback_reason(data: object) -> CliPermissionFallbackReasonEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                fallback_reason_type_0 = CliPermissionFallbackReasonEnum(data)

                return fallback_reason_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CliPermissionFallbackReasonEnum | None | Unset, data)

        fallback_reason = _parse_fallback_reason(d.pop("FallbackReason", UNSET))

        cli_permission_resolution = cls(
            requested=requested,
            effective=effective,
            source=source,
            note=note,
            fallback_reason=fallback_reason,
        )

        cli_permission_resolution.additional_properties = d
        return cli_permission_resolution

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
