from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.freeze_scope_enum import FreezeScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FreezeRequest")

_WIRE_NAMES = camel_names(
    "Scope",
    "ScopeId",
    "TenantId",
    "Reason",
    "Cancel",
)


@_attrs_define
class FreezeRequest:
    """
    Attributes:
        scope (FreezeScopeEnum | Unset):
        scope_id (None | str | Unset):
        tenant_id (None | str | Unset):
        reason (None | str | Unset):
        cancel (bool | Unset):
    """

    scope: FreezeScopeEnum | Unset = UNSET
    scope_id: None | str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    cancel: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        scope: str | Unset = UNSET
        if not isinstance(self.scope, Unset):
            scope = self.scope.value

        scope_id: None | str | Unset
        if isinstance(self.scope_id, Unset):
            scope_id = UNSET
        else:
            scope_id = self.scope_id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        cancel = self.cancel

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if scope_id is not UNSET:
            field_dict["ScopeId"] = scope_id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if cancel is not UNSET:
            field_dict["Cancel"] = cancel

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _scope = d.pop("Scope", UNSET)
        scope: FreezeScopeEnum | Unset
        if isinstance(_scope, Unset):
            scope = UNSET
        else:
            scope = FreezeScopeEnum(_scope)

        def _parse_scope_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scope_id = _parse_scope_id(d.pop("ScopeId", UNSET))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        cancel = d.pop("Cancel", UNSET)

        freeze_request = cls(
            scope=scope,
            scope_id=scope_id,
            tenant_id=tenant_id,
            reason=reason,
            cancel=cancel,
        )

        freeze_request.additional_properties = d
        return freeze_request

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
