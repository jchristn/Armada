from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="EvaluationSetApproval")

_WIRE_NAMES = camel_names(
    "PackId",
    "CreatedUtc",
    "TenantId",
    "ApprovedByUserId",
    "AuthorEmployeeId",
    "Reason",
)


@_attrs_define
class EvaluationSetApproval:
    """
    Attributes:
        pack_id (str):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        approved_by_user_id (None | str | Unset):
        author_employee_id (None | str | Unset):
        reason (None | str | Unset):
    """

    pack_id: str
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    approved_by_user_id: None | str | Unset = UNSET
    author_employee_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        pack_id = self.pack_id

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        approved_by_user_id: None | str | Unset
        if isinstance(self.approved_by_user_id, Unset):
            approved_by_user_id = UNSET
        else:
            approved_by_user_id = self.approved_by_user_id

        author_employee_id: None | str | Unset
        if isinstance(self.author_employee_id, Unset):
            author_employee_id = UNSET
        else:
            author_employee_id = self.author_employee_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "PackId": pack_id,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if approved_by_user_id is not UNSET:
            field_dict["ApprovedByUserId"] = approved_by_user_id
        if author_employee_id is not UNSET:
            field_dict["AuthorEmployeeId"] = author_employee_id
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        pack_id = d.pop("PackId")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_approved_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        approved_by_user_id = _parse_approved_by_user_id(d.pop("ApprovedByUserId", UNSET))

        def _parse_author_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author_employee_id = _parse_author_employee_id(d.pop("AuthorEmployeeId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        evaluation_set_approval = cls(
            pack_id=pack_id,
            created_utc=created_utc,
            tenant_id=tenant_id,
            approved_by_user_id=approved_by_user_id,
            author_employee_id=author_employee_id,
            reason=reason,
        )

        evaluation_set_approval.additional_properties = d
        return evaluation_set_approval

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
