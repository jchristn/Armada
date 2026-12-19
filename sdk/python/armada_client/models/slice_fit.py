from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tier_enum import CaptainTierEnum
from ..models.duty_enum import DutyEnum
from ..models.slice_choice_source_enum import SliceChoiceSourceEnum
from ..models.slice_fit_result_enum import SliceFitResultEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_target import CaptainTarget
    from ..models.slice_estimate import SliceEstimate
    from ..models.slice_limit import SliceLimit


T = TypeVar("T", bound="SliceFit")

_WIRE_NAMES = camel_names(
    "Slice",
    "Duty",
    "ChosenBy",
    "TierFromEnvelope",
    "Limit",
    "Result",
    "Reasons",
    "CandidateCaptainIds",
    "CandidateCaptainCount",
    "Title",
    "EmployeeId",
    "EmployeeName",
    "CaptainTarget",
    "Tier",
    "Estimate",
    "Verifier",
)


@_attrs_define
class SliceFit:
    """
    Attributes:
        slice_ (int):
        duty (DutyEnum):
        chosen_by (SliceChoiceSourceEnum):
        tier_from_envelope (bool):
        limit (SliceLimit):
        result (SliceFitResultEnum):
        reasons (list[str]):
        candidate_captain_ids (list[str]):
        candidate_captain_count (int):
        title (None | str | Unset):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        captain_target (CaptainTarget | None | Unset):
        tier (CaptainTierEnum | None | Unset):
        estimate (None | SliceEstimate | Unset):
        verifier (None | str | Unset):
    """

    slice_: int
    duty: DutyEnum
    chosen_by: SliceChoiceSourceEnum
    tier_from_envelope: bool
    limit: SliceLimit
    result: SliceFitResultEnum
    reasons: list[str]
    candidate_captain_ids: list[str]
    candidate_captain_count: int
    title: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    captain_target: CaptainTarget | None | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    estimate: None | SliceEstimate | Unset = UNSET
    verifier: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target import CaptainTarget  # noqa: PLC0415
        from ..models.slice_estimate import SliceEstimate  # noqa: PLC0415

        slice_ = self.slice_

        duty = self.duty.value

        chosen_by = self.chosen_by.value

        tier_from_envelope = self.tier_from_envelope

        limit = self.limit.to_dict()

        result = self.result.value

        reasons = self.reasons

        candidate_captain_ids = self.candidate_captain_ids

        candidate_captain_count = self.candidate_captain_count

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        captain_target: dict[str, Any] | None | Unset
        if isinstance(self.captain_target, Unset):
            captain_target = UNSET
        elif isinstance(self.captain_target, CaptainTarget):
            captain_target = self.captain_target.to_dict()
        else:
            captain_target = self.captain_target

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        estimate: dict[str, Any] | None | Unset
        if isinstance(self.estimate, Unset):
            estimate = UNSET
        elif isinstance(self.estimate, SliceEstimate):
            estimate = self.estimate.to_dict()
        else:
            estimate = self.estimate

        verifier: None | str | Unset
        if isinstance(self.verifier, Unset):
            verifier = UNSET
        else:
            verifier = self.verifier

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Slice": slice_,
                "Duty": duty,
                "ChosenBy": chosen_by,
                "TierFromEnvelope": tier_from_envelope,
                "Limit": limit,
                "Result": result,
                "Reasons": reasons,
                "CandidateCaptainIds": candidate_captain_ids,
                "CandidateCaptainCount": candidate_captain_count,
            }
        )
        if title is not UNSET:
            field_dict["Title"] = title
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if captain_target is not UNSET:
            field_dict["CaptainTarget"] = captain_target
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if estimate is not UNSET:
            field_dict["Estimate"] = estimate
        if verifier is not UNSET:
            field_dict["Verifier"] = verifier

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_target import CaptainTarget  # noqa: PLC0415
        from ..models.slice_estimate import SliceEstimate  # noqa: PLC0415
        from ..models.slice_limit import SliceLimit  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        slice_ = d.pop("Slice")

        duty = DutyEnum(d.pop("Duty"))

        chosen_by = SliceChoiceSourceEnum(d.pop("ChosenBy"))

        tier_from_envelope = d.pop("TierFromEnvelope")

        limit = SliceLimit.from_dict(d.pop("Limit"))

        result = SliceFitResultEnum(d.pop("Result"))

        reasons = cast(list[str], d.pop("Reasons"))

        candidate_captain_ids = cast(list[str], d.pop("CandidateCaptainIds"))

        candidate_captain_count = d.pop("CandidateCaptainCount")

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_captain_target(data: object) -> CaptainTarget | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                captain_target_type_0 = CaptainTarget.from_dict(data)

                return captain_target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTarget | None | Unset, data)

        captain_target = _parse_captain_target(d.pop("CaptainTarget", UNSET))

        def _parse_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                tier_type_0 = CaptainTierEnum(data)

                return tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        tier = _parse_tier(d.pop("Tier", UNSET))

        def _parse_estimate(data: object) -> None | SliceEstimate | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                estimate_type_0 = SliceEstimate.from_dict(data)

                return estimate_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SliceEstimate | Unset, data)

        estimate = _parse_estimate(d.pop("Estimate", UNSET))

        def _parse_verifier(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verifier = _parse_verifier(d.pop("Verifier", UNSET))

        slice_fit = cls(
            slice_=slice_,
            duty=duty,
            chosen_by=chosen_by,
            tier_from_envelope=tier_from_envelope,
            limit=limit,
            result=result,
            reasons=reasons,
            candidate_captain_ids=candidate_captain_ids,
            candidate_captain_count=candidate_captain_count,
            title=title,
            employee_id=employee_id,
            employee_name=employee_name,
            captain_target=captain_target,
            tier=tier,
            estimate=estimate,
            verifier=verifier,
        )

        slice_fit.additional_properties = d
        return slice_fit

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
