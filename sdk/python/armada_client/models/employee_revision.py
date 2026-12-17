from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.employee_revision_origin_enum import EmployeeRevisionOriginEnum
from ..models.employee_revision_state_enum import EmployeeRevisionStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.employee_definition import EmployeeDefinition


T = TypeVar("T", bound="EmployeeRevision")

_WIRE_NAMES = camel_names(
    "Id",
    "EmployeeId",
    "Number",
    "State",
    "Origin",
    "Evidence",
    "Definition",
    "ContentHash",
    "CreatedUtc",
    "TenantId",
    "AuthorUserId",
    "AuthorEmployeeId",
    "DirectedByUserId",
    "Reason",
    "RestoredRevisionId",
)


@_attrs_define
class EmployeeRevision:
    """
    Attributes:
        id (str):
        employee_id (str):
        number (int):
        state (EmployeeRevisionStateEnum):
        origin (EmployeeRevisionOriginEnum):
        evidence (list[str]):
        definition (EmployeeDefinition):
        content_hash (str):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        author_user_id (None | str | Unset):
        author_employee_id (None | str | Unset):
        directed_by_user_id (None | str | Unset):
        reason (None | str | Unset):
        restored_revision_id (None | str | Unset):
    """

    id: str
    employee_id: str
    number: int
    state: EmployeeRevisionStateEnum
    origin: EmployeeRevisionOriginEnum
    evidence: list[str]
    definition: EmployeeDefinition
    content_hash: str
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    author_user_id: None | str | Unset = UNSET
    author_employee_id: None | str | Unset = UNSET
    directed_by_user_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    restored_revision_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        employee_id = self.employee_id

        number = self.number

        state = self.state.value

        origin = self.origin.value

        evidence = self.evidence

        definition = self.definition.to_dict()

        content_hash = self.content_hash

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        author_user_id: None | str | Unset
        if isinstance(self.author_user_id, Unset):
            author_user_id = UNSET
        else:
            author_user_id = self.author_user_id

        author_employee_id: None | str | Unset
        if isinstance(self.author_employee_id, Unset):
            author_employee_id = UNSET
        else:
            author_employee_id = self.author_employee_id

        directed_by_user_id: None | str | Unset
        if isinstance(self.directed_by_user_id, Unset):
            directed_by_user_id = UNSET
        else:
            directed_by_user_id = self.directed_by_user_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        restored_revision_id: None | str | Unset
        if isinstance(self.restored_revision_id, Unset):
            restored_revision_id = UNSET
        else:
            restored_revision_id = self.restored_revision_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "EmployeeId": employee_id,
                "Number": number,
                "State": state,
                "Origin": origin,
                "Evidence": evidence,
                "Definition": definition,
                "ContentHash": content_hash,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if author_user_id is not UNSET:
            field_dict["AuthorUserId"] = author_user_id
        if author_employee_id is not UNSET:
            field_dict["AuthorEmployeeId"] = author_employee_id
        if directed_by_user_id is not UNSET:
            field_dict["DirectedByUserId"] = directed_by_user_id
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if restored_revision_id is not UNSET:
            field_dict["RestoredRevisionId"] = restored_revision_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_definition import EmployeeDefinition  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        employee_id = d.pop("EmployeeId")

        number = d.pop("Number")

        state = EmployeeRevisionStateEnum(d.pop("State"))

        origin = EmployeeRevisionOriginEnum(d.pop("Origin"))

        evidence = cast(list[str], d.pop("Evidence"))

        definition = EmployeeDefinition.from_dict(d.pop("Definition"))

        content_hash = d.pop("ContentHash")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_author_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author_user_id = _parse_author_user_id(d.pop("AuthorUserId", UNSET))

        def _parse_author_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author_employee_id = _parse_author_employee_id(d.pop("AuthorEmployeeId", UNSET))

        def _parse_directed_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        directed_by_user_id = _parse_directed_by_user_id(d.pop("DirectedByUserId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_restored_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        restored_revision_id = _parse_restored_revision_id(d.pop("RestoredRevisionId", UNSET))

        employee_revision = cls(
            id=id,
            employee_id=employee_id,
            number=number,
            state=state,
            origin=origin,
            evidence=evidence,
            definition=definition,
            content_hash=content_hash,
            created_utc=created_utc,
            tenant_id=tenant_id,
            author_user_id=author_user_id,
            author_employee_id=author_employee_id,
            directed_by_user_id=directed_by_user_id,
            reason=reason,
            restored_revision_id=restored_revision_id,
        )

        employee_revision.additional_properties = d
        return employee_revision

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
