from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_change import AuthorityChange
    from ..models.open_work_item import OpenWorkItem
    from ..models.organization_member import OrganizationMember
    from ..models.organization_refusal import OrganizationRefusal


T = TypeVar("T", bound="RetirePreview")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "EmployeeName",
    "DirectReports",
    "OpenWork",
    "StandingOrders",
    "SecretGrants",
    "Authority",
    "Refusals",
    "SuccessorId",
    "SuccessorName",
)


@_attrs_define
class RetirePreview:
    """
    Attributes:
        employee_id (str):
        employee_name (str):
        direct_reports (list[OrganizationMember]):
        open_work (list[OpenWorkItem]):
        standing_orders (list[str]):
        secret_grants (list[str]):
        authority (list[AuthorityChange]):
        refusals (list[OrganizationRefusal]):
        successor_id (None | str | Unset):
        successor_name (None | str | Unset):
    """

    employee_id: str
    employee_name: str
    direct_reports: list[OrganizationMember]
    open_work: list[OpenWorkItem]
    standing_orders: list[str]
    secret_grants: list[str]
    authority: list[AuthorityChange]
    refusals: list[OrganizationRefusal]
    successor_id: None | str | Unset = UNSET
    successor_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        employee_name = self.employee_name

        direct_reports = []
        for direct_reports_item_data in self.direct_reports:
            direct_reports_item = direct_reports_item_data.to_dict()
            direct_reports.append(direct_reports_item)

        open_work = []
        for open_work_item_data in self.open_work:
            open_work_item = open_work_item_data.to_dict()
            open_work.append(open_work_item)

        standing_orders = self.standing_orders

        secret_grants = self.secret_grants

        authority = []
        for authority_item_data in self.authority:
            authority_item = authority_item_data.to_dict()
            authority.append(authority_item)

        refusals = []
        for refusals_item_data in self.refusals:
            refusals_item = refusals_item_data.to_dict()
            refusals.append(refusals_item)

        successor_id: None | str | Unset
        if isinstance(self.successor_id, Unset):
            successor_id = UNSET
        else:
            successor_id = self.successor_id

        successor_name: None | str | Unset
        if isinstance(self.successor_name, Unset):
            successor_name = UNSET
        else:
            successor_name = self.successor_name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "DirectReports": direct_reports,
                "OpenWork": open_work,
                "StandingOrders": standing_orders,
                "SecretGrants": secret_grants,
                "Authority": authority,
                "Refusals": refusals,
            }
        )
        if successor_id is not UNSET:
            field_dict["SuccessorId"] = successor_id
        if successor_name is not UNSET:
            field_dict["SuccessorName"] = successor_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_change import AuthorityChange  # noqa: PLC0415
        from ..models.open_work_item import OpenWorkItem  # noqa: PLC0415
        from ..models.organization_member import OrganizationMember  # noqa: PLC0415
        from ..models.organization_refusal import OrganizationRefusal  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        direct_reports = []
        _direct_reports = d.pop("DirectReports")
        for direct_reports_item_data in _direct_reports:
            direct_reports_item = OrganizationMember.from_dict(direct_reports_item_data)

            direct_reports.append(direct_reports_item)

        open_work = []
        _open_work = d.pop("OpenWork")
        for open_work_item_data in _open_work:
            open_work_item = OpenWorkItem.from_dict(open_work_item_data)

            open_work.append(open_work_item)

        standing_orders = cast(list[str], d.pop("StandingOrders"))

        secret_grants = cast(list[str], d.pop("SecretGrants"))

        authority = []
        _authority = d.pop("Authority")
        for authority_item_data in _authority:
            authority_item = AuthorityChange.from_dict(authority_item_data)

            authority.append(authority_item)

        refusals = []
        _refusals = d.pop("Refusals")
        for refusals_item_data in _refusals:
            refusals_item = OrganizationRefusal.from_dict(refusals_item_data)

            refusals.append(refusals_item)

        def _parse_successor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        successor_id = _parse_successor_id(d.pop("SuccessorId", UNSET))

        def _parse_successor_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        successor_name = _parse_successor_name(d.pop("SuccessorName", UNSET))

        retire_preview = cls(
            employee_id=employee_id,
            employee_name=employee_name,
            direct_reports=direct_reports,
            open_work=open_work,
            standing_orders=standing_orders,
            secret_grants=secret_grants,
            authority=authority,
            refusals=refusals,
            successor_id=successor_id,
            successor_name=successor_name,
        )

        retire_preview.additional_properties = d
        return retire_preview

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
