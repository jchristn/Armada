from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.employee_exposure_enum import EmployeeExposureEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.agent_card import AgentCard
    from ..models.agent_card_lint import AgentCardLint
    from ..models.agent_card_overrides import AgentCardOverrides


T = TypeVar("T", bound="AgentCardDetail")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Handle",
    "Exposure",
    "Card",
    "Overrides",
    "Lint",
    "RevisionNumber",
)


@_attrs_define
class AgentCardDetail:
    """
    Attributes:
        employee_id (str):
        handle (str):
        exposure (EmployeeExposureEnum):
        card (AgentCard):
        overrides (AgentCardOverrides):
        lint (AgentCardLint):
        revision_number (int | None | Unset):
    """

    employee_id: str
    handle: str
    exposure: EmployeeExposureEnum
    card: AgentCard
    overrides: AgentCardOverrides
    lint: AgentCardLint
    revision_number: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        handle = self.handle

        exposure = self.exposure.value

        card = self.card.to_dict()

        overrides = self.overrides.to_dict()

        lint = self.lint.to_dict()

        revision_number: int | None | Unset
        if isinstance(self.revision_number, Unset):
            revision_number = UNSET
        else:
            revision_number = self.revision_number

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Handle": handle,
                "Exposure": exposure,
                "Card": card,
                "Overrides": overrides,
                "Lint": lint,
            }
        )
        if revision_number is not UNSET:
            field_dict["RevisionNumber"] = revision_number

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.agent_card import AgentCard  # noqa: PLC0415
        from ..models.agent_card_lint import AgentCardLint  # noqa: PLC0415
        from ..models.agent_card_overrides import AgentCardOverrides  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        handle = d.pop("Handle")

        exposure = EmployeeExposureEnum(d.pop("Exposure"))

        card = AgentCard.from_dict(d.pop("Card"))

        overrides = AgentCardOverrides.from_dict(d.pop("Overrides"))

        lint = AgentCardLint.from_dict(d.pop("Lint"))

        def _parse_revision_number(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        revision_number = _parse_revision_number(d.pop("RevisionNumber", UNSET))

        agent_card_detail = cls(
            employee_id=employee_id,
            handle=handle,
            exposure=exposure,
            card=card,
            overrides=overrides,
            lint=lint,
            revision_number=revision_number,
        )

        agent_card_detail.additional_properties = d
        return agent_card_detail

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
