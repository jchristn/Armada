from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_scope import AuthorityScope


T = TypeVar("T", bound="StandingAllowPreview")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "EmployeeName",
    "Kind",
    "KindText",
    "Scopes",
    "RevokeHref",
    "ApprovedBefore",
    "DeniedBefore",
)


@_attrs_define
class StandingAllowPreview:
    """
    Attributes:
        employee_id (str):
        employee_name (str):
        kind (AuthorityKindEnum):
        kind_text (str):
        scopes (list[AuthorityScope]):
        revoke_href (str):
        approved_before (int):
        denied_before (int):
    """

    employee_id: str
    employee_name: str
    kind: AuthorityKindEnum
    kind_text: str
    scopes: list[AuthorityScope]
    revoke_href: str
    approved_before: int
    denied_before: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        employee_name = self.employee_name

        kind = self.kind.value

        kind_text = self.kind_text

        scopes = []
        for scopes_item_data in self.scopes:
            scopes_item = scopes_item_data.to_dict()
            scopes.append(scopes_item)

        revoke_href = self.revoke_href

        approved_before = self.approved_before

        denied_before = self.denied_before

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "Kind": kind,
                "KindText": kind_text,
                "Scopes": scopes,
                "RevokeHref": revoke_href,
                "ApprovedBefore": approved_before,
                "DeniedBefore": denied_before,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_scope import AuthorityScope  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        kind = AuthorityKindEnum(d.pop("Kind"))

        kind_text = d.pop("KindText")

        scopes = []
        _scopes = d.pop("Scopes")
        for scopes_item_data in _scopes:
            scopes_item = AuthorityScope.from_dict(scopes_item_data)

            scopes.append(scopes_item)

        revoke_href = d.pop("RevokeHref")

        approved_before = d.pop("ApprovedBefore")

        denied_before = d.pop("DeniedBefore")

        standing_allow_preview = cls(
            employee_id=employee_id,
            employee_name=employee_name,
            kind=kind,
            kind_text=kind_text,
            scopes=scopes,
            revoke_href=revoke_href,
            approved_before=approved_before,
            denied_before=denied_before,
        )

        standing_allow_preview.additional_properties = d
        return standing_allow_preview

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
