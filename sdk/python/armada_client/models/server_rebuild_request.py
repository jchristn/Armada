from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ServerRebuildRequest")

_WIRE_NAMES = camel_names(
    "SourcePath",
    "Ref",
    "SkipDashboard",
    "RollbackTimeoutSeconds",
)


@_attrs_define
class ServerRebuildRequest:
    """
    Attributes:
        source_path (None | str | Unset):
        ref (None | str | Unset):
        skip_dashboard (bool | Unset):
        rollback_timeout_seconds (int | Unset):
    """

    source_path: None | str | Unset = UNSET
    ref: None | str | Unset = UNSET
    skip_dashboard: bool | Unset = UNSET
    rollback_timeout_seconds: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        source_path: None | str | Unset
        if isinstance(self.source_path, Unset):
            source_path = UNSET
        else:
            source_path = self.source_path

        ref: None | str | Unset
        if isinstance(self.ref, Unset):
            ref = UNSET
        else:
            ref = self.ref

        skip_dashboard = self.skip_dashboard

        rollback_timeout_seconds = self.rollback_timeout_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if source_path is not UNSET:
            field_dict["SourcePath"] = source_path
        if ref is not UNSET:
            field_dict["Ref"] = ref
        if skip_dashboard is not UNSET:
            field_dict["SkipDashboard"] = skip_dashboard
        if rollback_timeout_seconds is not UNSET:
            field_dict["RollbackTimeoutSeconds"] = rollback_timeout_seconds

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_source_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_path = _parse_source_path(d.pop("SourcePath", UNSET))

        def _parse_ref(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        ref = _parse_ref(d.pop("Ref", UNSET))

        skip_dashboard = d.pop("SkipDashboard", UNSET)

        rollback_timeout_seconds = d.pop("RollbackTimeoutSeconds", UNSET)

        server_rebuild_request = cls(
            source_path=source_path,
            ref=ref,
            skip_dashboard=skip_dashboard,
            rollback_timeout_seconds=rollback_timeout_seconds,
        )

        server_rebuild_request.additional_properties = d
        return server_rebuild_request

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
