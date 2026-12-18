from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.freeze_scope_enum import FreezeScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.freeze_work import FreezeWork


T = TypeVar("T", bound="FreezePreview")

_WIRE_NAMES = camel_names(
    "Scope",
    "Cancel",
    "Work",
    "ScopeId",
    "TenantId",
)


@_attrs_define
class FreezePreview:
    """
    Attributes:
        scope (FreezeScopeEnum):
        cancel (bool):
        work (FreezeWork):
        scope_id (None | str | Unset):
        tenant_id (None | str | Unset):
    """

    scope: FreezeScopeEnum
    cancel: bool
    work: FreezeWork
    scope_id: None | str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        scope = self.scope.value

        cancel = self.cancel

        work = self.work.to_dict()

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Scope": scope,
                "Cancel": cancel,
                "Work": work,
            }
        )
        if scope_id is not UNSET:
            field_dict["ScopeId"] = scope_id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.freeze_work import FreezeWork  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        scope = FreezeScopeEnum(d.pop("Scope"))

        cancel = d.pop("Cancel")

        work = FreezeWork.from_dict(d.pop("Work"))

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

        freeze_preview = cls(
            scope=scope,
            cancel=cancel,
            work=work,
            scope_id=scope_id,
            tenant_id=tenant_id,
        )

        freeze_preview.additional_properties = d
        return freeze_preview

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
