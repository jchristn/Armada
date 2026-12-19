from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.vessel_scaffold_outcome_enum import VesselScaffoldOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_decision import AuthorityDecision
    from ..models.vessel import Vessel
    from ..models.vessel_scaffold import VesselScaffold


T = TypeVar("T", bound="VesselScaffoldResult")

_WIRE_NAMES = camel_names(
    "Outcome",
    "Problems",
    "Message",
    "Scaffold",
    "Vessel",
    "ProposalId",
    "Decision",
)


@_attrs_define
class VesselScaffoldResult:
    """
    Attributes:
        outcome (VesselScaffoldOutcomeEnum):
        problems (list[str]):
        message (str):
        scaffold (None | Unset | VesselScaffold):
        vessel (None | Unset | Vessel):
        proposal_id (None | str | Unset):
        decision (AuthorityDecision | None | Unset):
    """

    outcome: VesselScaffoldOutcomeEnum
    problems: list[str]
    message: str
    scaffold: None | Unset | VesselScaffold = UNSET
    vessel: None | Unset | Vessel = UNSET
    proposal_id: None | str | Unset = UNSET
    decision: AuthorityDecision | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.authority_decision import AuthorityDecision  # noqa: PLC0415
        from ..models.vessel import Vessel  # noqa: PLC0415
        from ..models.vessel_scaffold import VesselScaffold  # noqa: PLC0415

        outcome = self.outcome.value

        problems = self.problems

        message = self.message

        scaffold: dict[str, Any] | None | Unset
        if isinstance(self.scaffold, Unset):
            scaffold = UNSET
        elif isinstance(self.scaffold, VesselScaffold):
            scaffold = self.scaffold.to_dict()
        else:
            scaffold = self.scaffold

        vessel: dict[str, Any] | None | Unset
        if isinstance(self.vessel, Unset):
            vessel = UNSET
        elif isinstance(self.vessel, Vessel):
            vessel = self.vessel.to_dict()
        else:
            vessel = self.vessel

        proposal_id: None | str | Unset
        if isinstance(self.proposal_id, Unset):
            proposal_id = UNSET
        else:
            proposal_id = self.proposal_id

        decision: dict[str, Any] | None | Unset
        if isinstance(self.decision, Unset):
            decision = UNSET
        elif isinstance(self.decision, AuthorityDecision):
            decision = self.decision.to_dict()
        else:
            decision = self.decision

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Outcome": outcome,
                "Problems": problems,
                "Message": message,
            }
        )
        if scaffold is not UNSET:
            field_dict["Scaffold"] = scaffold
        if vessel is not UNSET:
            field_dict["Vessel"] = vessel
        if proposal_id is not UNSET:
            field_dict["ProposalId"] = proposal_id
        if decision is not UNSET:
            field_dict["Decision"] = decision

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_decision import AuthorityDecision  # noqa: PLC0415
        from ..models.vessel import Vessel  # noqa: PLC0415
        from ..models.vessel_scaffold import VesselScaffold  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        outcome = VesselScaffoldOutcomeEnum(d.pop("Outcome"))

        problems = cast(list[str], d.pop("Problems"))

        message = d.pop("Message")

        def _parse_scaffold(data: object) -> None | Unset | VesselScaffold:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                scaffold_type_0 = VesselScaffold.from_dict(data)

                return scaffold_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VesselScaffold, data)

        scaffold = _parse_scaffold(d.pop("Scaffold", UNSET))

        def _parse_vessel(data: object) -> None | Unset | Vessel:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                vessel_type_0 = Vessel.from_dict(data)

                return vessel_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | Vessel, data)

        vessel = _parse_vessel(d.pop("Vessel", UNSET))

        def _parse_proposal_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        proposal_id = _parse_proposal_id(d.pop("ProposalId", UNSET))

        def _parse_decision(data: object) -> AuthorityDecision | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                decision_type_0 = AuthorityDecision.from_dict(data)

                return decision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AuthorityDecision | None | Unset, data)

        decision = _parse_decision(d.pop("Decision", UNSET))

        vessel_scaffold_result = cls(
            outcome=outcome,
            problems=problems,
            message=message,
            scaffold=scaffold,
            vessel=vessel,
            proposal_id=proposal_id,
            decision=decision,
        )

        vessel_scaffold_result.additional_properties = d
        return vessel_scaffold_result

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
