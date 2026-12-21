from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.proposal_status_enum import ProposalStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.company_reorganization_step import CompanyReorganizationStep


T = TypeVar("T", bound="CompanyReorganizationPlan")

_WIRE_NAMES = camel_names(
    "TenantId",
    "Steps",
    "InPlace",
    "Applied",
    "Declined",
    "ProposalId",
    "ProposalStatus",
)


@_attrs_define
class CompanyReorganizationPlan:
    """
    Attributes:
        tenant_id (str):
        steps (list[CompanyReorganizationStep]):
        in_place (bool):
        applied (bool):
        declined (bool):
        proposal_id (None | str | Unset):
        proposal_status (None | ProposalStatusEnum | Unset):
    """

    tenant_id: str
    steps: list[CompanyReorganizationStep]
    in_place: bool
    applied: bool
    declined: bool
    proposal_id: None | str | Unset = UNSET
    proposal_status: None | ProposalStatusEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id = self.tenant_id

        steps = []
        for steps_item_data in self.steps:
            steps_item = steps_item_data.to_dict()
            steps.append(steps_item)

        in_place = self.in_place

        applied = self.applied

        declined = self.declined

        proposal_id: None | str | Unset
        if isinstance(self.proposal_id, Unset):
            proposal_id = UNSET
        else:
            proposal_id = self.proposal_id

        proposal_status: None | str | Unset
        if isinstance(self.proposal_status, Unset):
            proposal_status = UNSET
        elif isinstance(self.proposal_status, ProposalStatusEnum):
            proposal_status = self.proposal_status.value
        else:
            proposal_status = self.proposal_status

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TenantId": tenant_id,
                "Steps": steps,
                "InPlace": in_place,
                "Applied": applied,
                "Declined": declined,
            }
        )
        if proposal_id is not UNSET:
            field_dict["ProposalId"] = proposal_id
        if proposal_status is not UNSET:
            field_dict["ProposalStatus"] = proposal_status

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.company_reorganization_step import CompanyReorganizationStep  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tenant_id = d.pop("TenantId")

        steps = []
        _steps = d.pop("Steps")
        for steps_item_data in _steps:
            steps_item = CompanyReorganizationStep.from_dict(steps_item_data)

            steps.append(steps_item)

        in_place = d.pop("InPlace")

        applied = d.pop("Applied")

        declined = d.pop("Declined")

        def _parse_proposal_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        proposal_id = _parse_proposal_id(d.pop("ProposalId", UNSET))

        def _parse_proposal_status(data: object) -> None | ProposalStatusEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                proposal_status_type_0 = ProposalStatusEnum(data)

                return proposal_status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ProposalStatusEnum | Unset, data)

        proposal_status = _parse_proposal_status(d.pop("ProposalStatus", UNSET))

        company_reorganization_plan = cls(
            tenant_id=tenant_id,
            steps=steps,
            in_place=in_place,
            applied=applied,
            declined=declined,
            proposal_id=proposal_id,
            proposal_status=proposal_status,
        )

        company_reorganization_plan.additional_properties = d
        return company_reorganization_plan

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
